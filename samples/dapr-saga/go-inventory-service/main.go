package main

import (
	"bytes"
	"context"
	"encoding/json"
	"fmt"
	"io"
	"log"
	"math/rand"
	"net/http"
	"os"
	"strings"
	"time"
)

const (
	topicOrderCreated         = "saga.order.created"
	topicInventoryReserved    = "saga.inventory.reserved"
	topicInventoryRejected    = "saga.inventory.rejected"
	topicInventoryRelease     = "saga.inventory.release"
	topicInventoryCompensated = "saga.inventory.compensated"
)

type orderCreatedEvent struct {
	SagaId       string    `json:"sagaId"`
	OrderNumber  string    `json:"orderNumber"`
	ProductCode  string    `json:"productCode"`
	Quantity     int       `json:"quantity"`
	ForceReject  bool      `json:"forceReject"`
	CreationTime time.Time `json:"creationTime"`
}

type inventoryReservedEvent struct {
	SagaId        string    `json:"sagaId"`
	OrderNumber   string    `json:"orderNumber"`
	ReservationId string    `json:"reservationId"`
	CreationTime  time.Time `json:"creationTime"`
}

type inventoryRejectedEvent struct {
	SagaId       string    `json:"sagaId"`
	OrderNumber  string    `json:"orderNumber"`
	Reason       string    `json:"reason"`
	CreationTime time.Time `json:"creationTime"`
}

type inventoryReleaseEvent struct {
	SagaId       string    `json:"sagaId"`
	OrderNumber  string    `json:"orderNumber"`
	Reason       string    `json:"reason"`
	CreationTime time.Time `json:"creationTime"`
}

type inventoryCompensatedEvent struct {
	SagaId       string    `json:"sagaId"`
	OrderNumber  string    `json:"orderNumber"`
	ReferenceId  string    `json:"referenceId"`
	CreationTime time.Time `json:"creationTime"`
}

type subscribeItem struct {
	PubsubName string `json:"pubsubname"`
	Topic      string `json:"topic"`
	Route      string `json:"route"`
}

type daprTopicResponse struct {
	Status string `json:"status"`
}

type cloudEventEnvelope struct {
	Data json.RawMessage `json:"data"`
}

type publisher interface {
	Publish(ctx context.Context, topic string, data any) error
}

type daprPublisher struct {
	client     *http.Client
	pubsubName string
	baseURL    string
}

func newDaprPublisher(pubsubName string) *daprPublisher {
	daprHTTPPort := os.Getenv("DAPR_HTTP_PORT")
	if strings.TrimSpace(daprHTTPPort) == "" {
		daprHTTPPort = "3500"
	}

	return &daprPublisher{
		client:     &http.Client{Timeout: 8 * time.Second},
		pubsubName: pubsubName,
		baseURL:    fmt.Sprintf("http://127.0.0.1:%s/v1.0", daprHTTPPort),
	}
}

func (p *daprPublisher) Publish(ctx context.Context, topic string, data any) error {
	body, err := json.Marshal(data)
	if err != nil {
		return err
	}

	req, err := http.NewRequestWithContext(ctx, http.MethodPost, fmt.Sprintf("%s/publish/%s/%s", p.baseURL, p.pubsubName, topic), bytes.NewReader(body))
	if err != nil {
		return err
	}
	req.Header.Set("Content-Type", "application/json")

	resp, err := p.client.Do(req)
	if err != nil {
		return err
	}
	defer resp.Body.Close()

	if resp.StatusCode >= 300 {
		rspBody, _ := io.ReadAll(resp.Body)
		return fmt.Errorf("publish topic %s failed: status=%d body=%s", topic, resp.StatusCode, string(rspBody))
	}

	return nil
}

type inventoryService struct {
	publisher publisher
	logger    *log.Logger
}

func newInventoryService(p publisher, logger *log.Logger) *inventoryService {
	return &inventoryService{publisher: p, logger: logger}
}

func (s *inventoryService) registerRoutes(mux *http.ServeMux) {
	mux.HandleFunc("/healthz", s.handleHealth)
	mux.HandleFunc("/dapr/subscribe", s.handleSubscribe)
	mux.HandleFunc("/events/order-created", s.handleOrderCreated)
	mux.HandleFunc("/events/inventory-release", s.handleInventoryRelease)
}

func (s *inventoryService) handleHealth(w http.ResponseWriter, _ *http.Request) {
	writeJSON(w, http.StatusOK, map[string]string{"status": "ok"})
}

func (s *inventoryService) handleSubscribe(w http.ResponseWriter, _ *http.Request) {
	items := []subscribeItem{
		{PubsubName: "pubsub", Topic: topicOrderCreated, Route: "events/order-created"},
		{PubsubName: "pubsub", Topic: topicInventoryRelease, Route: "events/inventory-release"},
	}
	writeJSON(w, http.StatusOK, items)
}

func (s *inventoryService) handleOrderCreated(w http.ResponseWriter, r *http.Request) {
	var payload orderCreatedEvent
	if err := decodePayload(r, &payload); err != nil {
		writeJSON(w, http.StatusBadRequest, map[string]string{"error": err.Error()})
		return
	}

	shouldReject := payload.ForceReject || strings.EqualFold(payload.ProductCode, "REJECT-SKU")

	if shouldReject {
		rejected := inventoryRejectedEvent{
			SagaId:       payload.SagaId,
			OrderNumber:  payload.OrderNumber,
			Reason:       "inventory not enough",
			CreationTime: time.Now().UTC(),
		}

		if err := s.publisher.Publish(r.Context(), topicInventoryRejected, rejected); err != nil {
			s.logger.Printf("publish rejected event failed: %v", err)
			writeJSON(w, http.StatusInternalServerError, map[string]string{"error": err.Error()})
			return
		}

		writeJSON(w, http.StatusOK, daprTopicResponse{Status: "SUCCESS"})
		return
	}

	reserved := inventoryReservedEvent{
		SagaId:        payload.SagaId,
		OrderNumber:   payload.OrderNumber,
		ReservationId: fmt.Sprintf("RSV-%06d", rand.Intn(999999)),
		CreationTime:  time.Now().UTC(),
	}

	if err := s.publisher.Publish(r.Context(), topicInventoryReserved, reserved); err != nil {
		s.logger.Printf("publish reserved event failed: %v", err)
		writeJSON(w, http.StatusInternalServerError, map[string]string{"error": err.Error()})
		return
	}

	writeJSON(w, http.StatusOK, daprTopicResponse{Status: "SUCCESS"})
}

func (s *inventoryService) handleInventoryRelease(w http.ResponseWriter, r *http.Request) {
	var payload inventoryReleaseEvent
	if err := decodePayload(r, &payload); err != nil {
		writeJSON(w, http.StatusBadRequest, map[string]string{"error": err.Error()})
		return
	}

	compensated := inventoryCompensatedEvent{
		SagaId:       payload.SagaId,
		OrderNumber:  payload.OrderNumber,
		ReferenceId:  fmt.Sprintf("CMP-%s", payload.OrderNumber),
		CreationTime: time.Now().UTC(),
	}

	if err := s.publisher.Publish(r.Context(), topicInventoryCompensated, compensated); err != nil {
		s.logger.Printf("publish compensated event failed: %v", err)
		writeJSON(w, http.StatusInternalServerError, map[string]string{"error": err.Error()})
		return
	}

	writeJSON(w, http.StatusOK, daprTopicResponse{Status: "SUCCESS"})
}

func decodePayload[T any](r *http.Request, out *T) error {
	body, err := io.ReadAll(r.Body)
	if err != nil {
		return err
	}

	if len(body) == 0 {
		return fmt.Errorf("empty request body")
	}

	var top map[string]json.RawMessage
	if err := json.Unmarshal(body, &top); err != nil {
		return fmt.Errorf("invalid payload")
	}

	if rawData, ok := top["data"]; ok && len(rawData) > 0 {
		// Some brokers wrap CloudEvent data as a JSON string.
		var asString string
		if err := json.Unmarshal(rawData, &asString); err == nil && strings.TrimSpace(asString) != "" {
			if err := json.Unmarshal([]byte(asString), out); err != nil {
				return fmt.Errorf("invalid cloud event string data")
			}
			return nil
		}

		if err := json.Unmarshal(rawData, out); err != nil {
			return fmt.Errorf("invalid cloud event data")
		}
		return nil
	}

	if err := json.Unmarshal(body, out); err != nil {
		return fmt.Errorf("invalid payload body")
	}

	return nil
}

func writeJSON(w http.ResponseWriter, statusCode int, data any) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(statusCode)
	_ = json.NewEncoder(w).Encode(data)
}

func main() {
	rand.Seed(time.Now().UnixNano())

	logger := log.New(os.Stdout, "[inventory-go] ", log.LstdFlags)
	pubsubName := os.Getenv("DAPR_PUBSUB_NAME")
	if strings.TrimSpace(pubsubName) == "" {
		pubsubName = "pubsub"
	}

	svc := newInventoryService(newDaprPublisher(pubsubName), logger)

	mux := http.NewServeMux()
	svc.registerRoutes(mux)

	port := os.Getenv("APP_PORT")
	if strings.TrimSpace(port) == "" {
		port = "18081"
	}

	logger.Printf("inventory go service listening on :%s", port)
	if err := http.ListenAndServe(":"+port, mux); err != nil {
		logger.Fatalf("service stopped: %v", err)
	}
}
