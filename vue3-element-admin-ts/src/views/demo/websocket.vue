<template>
  <div class="app-container">
    <el-row :gutter="10">
      <el-col :span="12">
        <el-card>
          <el-row>
            <el-col :span="18">
              <el-input v-model="socketEndpoint" style="width: 200px" />
              <el-button
                type="primary"
                class="ml-5"
                :disabled="isConnected"
                @click="connectWebSocket"
              >
                连接
              </el-button>
              <el-button type="danger" :disabled="!isConnected" @click="disconnectWebSocket">
                断开
              </el-button>
            </el-col>
            <el-col :span="6" class="text-right">
              连接状态：
              <el-tag v-if="isConnected" type="success">已连接</el-tag>
              <el-tag v-else type="info">已断开</el-tag>
            </el-col>
          </el-row>
        </el-card>
        <el-card class="mt-5">
          <el-form label-width="90px">
            <el-form-item label="消息内容">
              <el-input v-model="rawMessage" type="textarea" />
            </el-form-item>
            <el-form-item>
              <el-button type="primary" :disabled="!isConnected" @click="sendRawMessage">
                发送原始消息
              </el-button>
              <el-button :disabled="!isConnected" @click="sendPing">发送 Ping</el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-col>
      <el-col :span="12">
        <el-card>
          <div class="chat-messages-wrapper">
            <div
              v-for="(message, index) in messages"
              :key="index"
              :class="[message.event === 'system' ? 'system-notice' : 'chat-message']"
            >
              <div class="chat-message__content">
                <div class="chat-message__sender">{{ message.event }}</div>
                <div class="text-gray-600">{{ formatPayload(message.payload) }}</div>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { useRawWebSocket } from "@/hooks/useRawWebSocket";
import { useUserStoreHook } from "@/store/modules/user.store";

const userStore = useUserStoreHook();
const socketEndpoint = ref(import.meta.env.VITE_APP_WS_ENDPOINT);
const rawMessage = ref("ping");

const { isConnected, messages, connect, disconnect, sendRaw, on } = useRawWebSocket();

on("forceOut", () => {
  ElMessage.warning("你已被强制退出");
  userStore.clearSessionAndCache();
  location.hash = "#/login";
});

function connectWebSocket() {
  void connect(socketEndpoint.value);
}

function disconnectWebSocket() {
  disconnect();
}

function sendRawMessage() {
  sendRaw(rawMessage.value);
}

function sendPing() {
  sendRaw("ping");
}

function formatPayload(payload: unknown) {
  if (typeof payload === "string") {
    return payload;
  }
  try {
    return JSON.stringify(payload);
  } catch {
    return String(payload);
  }
}

onMounted(() => {
  connectWebSocket();
});

onBeforeUnmount(() => {
  disconnectWebSocket();
});
</script>

<style scoped lang="scss">
.chat-messages-wrapper {
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.chat-message {
  max-width: 100%;
  padding: 10px;
  border-radius: 5px;
  background-color: var(--el-fill-color-light);
  &__content {
    display: flex;
    flex-direction: column;
    color: var(--el-text-color-primary);
  }
  &__sender {
    margin-bottom: 5px;
    font-weight: bold;
    color: var(--el-color-primary);
  }
}
.system-notice {
  align-self: center;
  padding: 5px 10px;
  font-size: 0.9em;
  color: var(--el-text-color-secondary);
  background-color: var(--el-fill-color-lighter);
  border-radius: 15px;
}
</style>
