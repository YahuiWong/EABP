package main

import (
	"bytes"
	"context"
	"encoding/json"
	"log"
	"net/http"
	"net/http/httptest"
	"testing"
)

type publishedMessage struct {
	topic string
	data  any
}

type fakePublisher struct {
	messages []publishedMessage
}

func (f *fakePublisher) Publish(_ context.Context, topic string, data any) error {
	f.messages = append(f.messages, publishedMessage{topic: topic, data: data})
	return nil
}

func TestHandleOrderCreated_ShouldPublishReserved(t *testing.T) {
	pub := &fakePublisher{}
	svc := newInventoryService(pub, log.Default())

	payload := orderCreatedEvent{SagaId: "s1", OrderNumber: "SO-1", ProductCode: "SKU-1", Quantity: 1}
	body, _ := json.Marshal(payload)
	req := httptest.NewRequest(http.MethodPost, "/events/order-created", bytes.NewReader(body))
	rec := httptest.NewRecorder()

	svc.handleOrderCreated(rec, req)

	if rec.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d", rec.Code)
	}

	if len(pub.messages) != 1 {
		t.Fatalf("expected 1 message, got %d", len(pub.messages))
	}

	if pub.messages[0].topic != topicInventoryReserved {
		t.Fatalf("expected topic %s, got %s", topicInventoryReserved, pub.messages[0].topic)
	}
}

func TestHandleOrderCreated_ShouldPublishRejected_WhenForceReject(t *testing.T) {
	pub := &fakePublisher{}
	svc := newInventoryService(pub, log.Default())

	payload := orderCreatedEvent{SagaId: "s2", OrderNumber: "SO-2", ProductCode: "SKU-2", Quantity: 2, ForceReject: true}
	body, _ := json.Marshal(payload)
	req := httptest.NewRequest(http.MethodPost, "/events/order-created", bytes.NewReader(body))
	rec := httptest.NewRecorder()

	svc.handleOrderCreated(rec, req)

	if rec.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d", rec.Code)
	}

	if len(pub.messages) != 1 {
		t.Fatalf("expected 1 message, got %d", len(pub.messages))
	}

	if pub.messages[0].topic != topicInventoryRejected {
		t.Fatalf("expected topic %s, got %s", topicInventoryRejected, pub.messages[0].topic)
	}
}

func TestHandleInventoryRelease_ShouldPublishCompensated(t *testing.T) {
	pub := &fakePublisher{}
	svc := newInventoryService(pub, log.Default())

	payload := inventoryReleaseEvent{SagaId: "s3", OrderNumber: "SO-3", Reason: "rollback"}
	body, _ := json.Marshal(payload)
	req := httptest.NewRequest(http.MethodPost, "/events/inventory-release", bytes.NewReader(body))
	rec := httptest.NewRecorder()

	svc.handleInventoryRelease(rec, req)

	if rec.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d", rec.Code)
	}

	if len(pub.messages) != 1 {
		t.Fatalf("expected 1 message, got %d", len(pub.messages))
	}

	if pub.messages[0].topic != topicInventoryCompensated {
		t.Fatalf("expected topic %s, got %s", topicInventoryCompensated, pub.messages[0].topic)
	}
}
