<template>
  <div class="chat-container">
    <!-- 会话列表区域 -->
    <el-card shadow="never" class="conversation-panel">
      <template #header>
        <div class="panel-header">
          <span class="title">聊天</span>
          <el-button type="primary" size="small" @click="createConversation">
            <el-icon><Plus /></el-icon>
            新对话
          </el-button>
        </div>
      </template>

      <!-- 搜索 -->
      <el-input
        v-model="conversationQuery.keyword"
        placeholder="搜索会话..."
        prefix-icon="Search"
        clearable
        style="margin-bottom: 10px"
        @input="loadConversations"
      />

      <!-- 会话列表 -->
      <el-scrollbar height="calc(100vh - 220px)">
        <div class="conversation-list">
          <div
            v-for="conv in conversations.items"
            :key="conv.id"
            :class="['conversation-item', { active: conv.id === currentConversation?.id }]"
            @click="selectConversation(conv)"
          >
            <div class="avatar">
              <el-avatar :size="40" :src="getAvatarUrl(conv)">
                {{ getAvatarText(conv) }}
              </el-avatar>
            </div>
            <div class="info">
              <div class="header">
                <span class="name">{{ conv.name }}</span>
                <span class="time">{{ formatTime(conv.lastMessageTime) }}</span>
              </div>
              <div class="last-message">
                <span v-if="conv.lastMessageContent" class="content">{{ conv.lastMessageContent }}</span>
                <span v-if="conv.unreadCount > 0" class="unread-badge">{{ conv.unreadCount }}</span>
              </div>
            </div>
          </div>

          <el-empty v-if="conversations.items.length === 0" description="暂无会话" />
        </div>
      </el-scrollbar>
    </el-card>

    <!-- 消息区域 -->
    <el-card shadow="never" class="message-panel" v-loading="messageLoading">
      <template #header>
        <div class="message-header" @click="showConversationInfo = true">
          <el-avatar :size="32" :src="getAvatarUrl(currentConversation)">
            {{ getAvatarText(currentConversation) }}
          </el-avatar>
          <div class="header-info">
            <span class="name">{{ currentConversation?.name }}</span>
            <span class="status" v-if="currentConversation">在线</span>
          </div>
        </div>
      </template>

      <!-- 消息列表 -->
      <div class="message-list" ref="messageListRef" @scroll="handleMessageScroll">
        <div
          v-for="(msg, index) in messages.items"
          :key="msg.id"
          :class="['message-item', { 'self': msg.senderId === currentUser?.id }]"
        >
          <el-avatar
            v-if="msg.senderId !== currentUser?.id"
            :size="32"
            class="avatar-left"
          >
            {{ getSenderAvatarText(msg) }}
          </el-avatar>
          <div class="content-wrapper">
            <div class="bubble">
              <div class="bubble-content">{{ msg.content }}</div>
              <div class="meta">
                <span class="time">{{ formatDateTime(msg.creationTime) }}</span>
                <span v-if="msg.senderId === currentUser?.id" class="status">
                  {{ msg.status === 'Read' ? '已读' : msg.status === 'Delivered' ? '已送达' : '发送中' }}
                </span>
              </div>
            </div>
          </div>
          <el-avatar
            v-if="msg.senderId === currentUser?.id"
            :size="32"
            class="avatar-right"
          >
            {{ getSenderAvatarText(msg) }}
          </el-avatar>
        </div>

        <div v-if="messages.items.length === 0" class="empty-message">
          <el-empty description="开始聊天吧" />
        </div>
      </div>

      <!-- 输入区域 -->
      <div class="input-area">
        <el-input
          ref="messageInputRef"
          v-model="sendMessageContent"
          type="textarea"
          :rows="1"
          placeholder="输入消息..."
          resize="none"
          @keydown.enter.exact.prevent="sendMessage"
          @keydown.shift.enter.exact.prevent="addNewLine"
        />
        <el-button
          type="primary"
           circle
          @click="sendMessage"
          style="margin-left: 10px"
        />
      </div>
    </el-card>

    <!-- 对话信息弹窗 -->
    <el-dialog v-model="showConversationInfo" :title="currentConversation?.name" width="500px">
      <div class="conversation-info">
        <p><strong>类型：</strong>{{ currentConversation?.type === 'Private' ? '私聊' : '群聊' }}</p>
        <p><strong>创建时间：</strong>{{ formatDateTime(currentConversation?.creationTime) }}</p>
        <p v-if="currentConversation?.description">
          <strong>描述：</strong>{{ currentConversation.description }}
        </p>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, onBeforeUnmount, nextTick, computed } from "vue";
import { useRoute } from "vue-router";
import { ElMessage, ElMessageBox, ElNotification } from "element-plus";
import { Plus } from "@element-plus/icons-vue";

import ChatAPI, {
  type ConversationVO,
  type ConversationQuery,
  type MessageVO,
  type PagedResult,
} from "@/api/system/chat.api";
import { useUserStoreHook } from "@/store/modules/user.store";
import type { RealtimeEnvelope } from "@/utils/realtime-helpers";
import realtimeManager from "@/utils/realtime-manager";

const userStore = useUserStoreHook();
const currentUser = computed(() => userStore.userInfo);

const route = useRoute();

// 数据状态
const conversationQuery = reactive<ConversationQuery>({
  keyword: "",
});

const conversations = ref<PagedResult<ConversationVO>>({
  total: 0,
  items: [],
});

const currentConversation = ref<ConversationVO | null>(null);

const messageLoading = ref(false);
const messages = ref<PagedResult<MessageVO>>({
  total: 0,
  items: [],
});

// 分页加载状态
let messageSkipCount = 0;
const MESSAGE_PAGE_SIZE = 50;
let isLoadingMore = false;

const sendMessageContent = ref("");
const showConversationInfo = ref(false);

const messageListRef = ref<HTMLDivElement | null>(null);
const messageInputRef = ref();

// 加载会话列表
async function loadConversations() {
  try {
    const res = await ChatAPI.getConversations({
      ...conversationQuery,
      skipCount: 0,
      maxResultCount: 50,
    });
    conversations.value = res;
  } catch (error) {
    console.error("加载会话列表失败:", error);
    ElMessage.error("加载会话列表失败");
  }
}

// 加载消息历史
async function loadMessages(conversationId: string, append: boolean = false) {
  if (!append) {
    messageSkipCount = 0;
    messages.value = { total: 0, items: [] };
  }
  messageLoading.value = true;
  try {
    const res = await ChatAPI.getMessageHistory(conversationId, {
      skipCount: messageSkipCount,
      maxResultCount: MESSAGE_PAGE_SIZE,
    });
    if (append) {
      //  prepend new messages at the beginning
      messages.value.items = [...res.items, ...messages.value.items];
      messages.value.total = res.total;
    } else {
      messages.value = res;
      messageSkipCount += res.items.length;
    }

    if (!append) {
      // 滚动到底部
      await nextTick();
      scrollToBottom();
    }
  } catch (error) {
    console.error("加载消息历史失败:", error);
    ElMessage.error("加载消息历史失败");
  } finally {
    messageLoading.value = false;
    isLoadingMore = false;
  }
}

// 选择会话
async function selectConversation(conv: ConversationVO) {
  currentConversation.value = conv;
  await loadMessages(conv.id);

  // 标记为已读
  await ChatAPI.markAsRead({
    conversationId: conv.id,
    messageIds: [],
  });

  // 更新未读数
  conv.unreadCount = 0;
}

// 发送消息
async function sendMessage() {
  const content = sendMessageContent.value.trim();
  if (!content || !currentConversation.value) {
    return;
  }

  try {
    await ChatAPI.sendMessage({
      conversationId: currentConversation.value.id,
      type: "Text",
      content,
    });

    sendMessageContent.value = "";
    messageSkipCount = 0; // 发送新消息后重置分页
    await loadMessages(currentConversation.value.id);
    await loadConversations(); // 更新会话列表的最后消息
  } catch (error) {
    console.error("发送消息失败:", error);
    ElMessage.error("发送消息失败");
  }
}

// 添加换行
function addNewLine() {
  sendMessageContent.value += "\n";
}

// 滚动到底部
function scrollToBottom() {
  if (messageListRef.value) {
    messageListRef.value.scrollTop = messageListRef.value.scrollHeight;
  }
}

// 处理消息滚动（加载更多）
function handleMessageScroll(event: Event) {
  const target = event.target as HTMLDivElement;
  if (isLoadingMore) return;
  if (target.scrollTop < 100 && messageSkipCount < messages.value.total) {
    isLoadingMore = true;
    if (currentConversation.value) {
      loadMessages(currentConversation.value.id, true);
    }
  }
}

// 格式化时间
function formatTime(time?: string | Date): string {
  if (!time) return "";
  const date = new Date(time);
  const now = new Date();
  const diff = now.getTime() - date.getTime();
  const days = Math.floor(diff / (24 * 60 * 60 * 1000));

  if (days === 0) {
    return date.toLocaleTimeString("zh-CN", { hour: "2-digit", minute: "2-digit" });
  } else if (days === 1) {
    return "昨天";
  } else if (days < 7) {
    return date.toLocaleDateString("zh-CN", { weekday: "short" });
  } else {
    return date.toLocaleDateString("zh-CN", { month: "short", day: "numeric" });
  }
}

// 格式化日期时间
function formatDateTime(time?: string | Date): string {
  if (!time) return "";
  return new Date(time).toLocaleString("zh-CN");
}

// 获取头像 URL
function getAvatarUrl(conv: ConversationVO | null): string {
  // TODO: 从后端获取用户头像
  return "";
}

// 获取头像文字
function getAvatarText(conv: ConversationVO | null): string {
  if (!conv) return "";
  return conv.name.substring(0, 2).toUpperCase();
}

// 获取发送者头像文字
function getSenderAvatarText(msg: MessageVO): string {
  // TODO: 从后端获取用户信息
  return msg.senderId.substring(0, 2).toUpperCase();
}

// 创建新对话
async function createConversation() {
  try {
    const name = await ElMessageBox.prompt("请输入会话名称", "创建新对话", {
      inputPlaceholder: "会话名称",
      confirmButtonText: "确定",
      cancelButtonText: "取消",
    });

    const res = await ChatAPI.createConversation({
      type: "Private",
      name: name.value,
      members: [],
    });

    ElMessage.success("会话创建成功");
    loadConversations();
  } catch (error) {
    console.error("创建会话失败:", error);
    ElMessage.error("创建会话失败");
  }
}

// WebSocket 消息处理
function handleWebSocketMessage(envelope: RealtimeEnvelope) {
  if (envelope.event === "ChatMessage") {
    const payload = envelope.payload as Record<string, any> | undefined;
    const senderId = payload?.senderId;
    const conversationId = payload?.conversationId;
    const lastMessage = payload?.lastMessage || payload?.content || "";
    const creationTime = payload?.creationTime;
    const conversation = conversationId
      ? conversations.value.items.find(c => c.id === conversationId)
      : undefined;

    if (conversation) {
      conversation.lastMessageContent = lastMessage || conversation.lastMessageContent;
      conversation.lastMessageTime = creationTime || conversation.lastMessageTime;
    }

    // 如果是自己发送的消息，刷新当前会话消息列表
    if (currentConversation.value && senderId === currentUser.value?.id) {
      loadMessages(currentConversation.value.id);
      loadConversations();
      return;
    }

    // 如果当前正在查看该消息所属的会话，刷新消息并清零未读
    if (currentConversation.value && conversationId === currentConversation.value.id) {
      loadMessages(currentConversation.value.id);
      if (conversation) conversation.unreadCount = 0;
      return;
    }

    // 消息来自其他会话：更新未读数角标
    if (conversationId) {
      if (conversation) {
        conversation.unreadCount = (conversation.unreadCount || 0) + 1;
      } else {
        // 会话不在当前列表中，重新拉取会话列表
        loadConversations();
      }
    }

    // 非阻塞式提示（不阻断用户当前操作）
    const title = currentConversation.value?.name || "新消息";
    ElNotification({
      title,
      message: payload?.lastMessage || "您收到一条新消息",
      type: "info",
      position: "bottom-right",
      duration: 3000,
    });
  }
}

function exposeRealtimeStateForTests() {
  (window as any).chatRealtimeManager = realtimeManager;
  Object.defineProperty(window, "chatWebSocket", {
    configurable: true,
    get() {
      return {
        readyState: realtimeManager.getReadyState(),
      };
    },
  });
}

onMounted(() => {
  loadConversations();
  exposeRealtimeStateForTests();
  realtimeManager.on("ChatMessage", handleWebSocketMessage);
});

onBeforeUnmount(() => {
  realtimeManager.off("ChatMessage", handleWebSocketMessage);
  delete (window as any).chatRealtimeManager;
  delete (window as any).chatWebSocket;
});
</script>

<style scoped lang="scss">
.chat-container {
  display: flex;
  height: calc(100vh - 80px);
  gap: 10px;
  padding: 10px;
}

.conversation-panel {
  width: 320px;
  flex-shrink: 0;

  .panel-header {
    display: flex;
    justify-content: space-between;
    align-items: center;

    .title {
      font-size: 16px;
      font-weight: bold;
    }
  }

  .conversation-list {
    .conversation-item {
      display: flex;
      gap: 12px;
      padding: 12px;
      border-radius: 8px;
      cursor: pointer;
      transition: background-color 0.2s;

      &:hover {
        background-color: var(--el-fill-color-lighter);
      }

      &.active {
        background-color: var(--el-fill-color-light);
        border-left: 3px solid var(--el-color-primary);
      }

      .avatar {
        flex-shrink: 0;
      }

      .info {
        flex: 1;
        overflow: hidden;

        .header {
          display: flex;
          justify-content: space-between;
          align-items: center;
          margin-bottom: 4px;

          .name {
            font-weight: 500;
            font-size: 14px;
            color: var(--el-text-color-primary);
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
          }

          .time {
            font-size: 12px;
            color: var(--el-text-color-secondary);
          }
        }

        .last-message {
          display: flex;
          justify-content: space-between;
          align-items: center;

          .content {
            font-size: 12px;
            color: var(--el-text-color-secondary);
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
          }

          .unread-badge {
            display: inline-flex;
            justify-content: center;
            align-items: center;
            min-width: 18px;
            height: 18px;
            padding: 0 4px;
            background-color: var(--el-color-danger);
            color: #fff;
            border-radius: 9px;
            font-size: 12px;
          }
        }
      }
    }
  }
}

.message-panel {
  flex: 1;
  display: flex;
  flex-direction: column;

  .message-header {
    display: flex;
    align-items: center;
    gap: 10px;
    cursor: pointer;

    .header-info {
      .name {
        font-weight: 500;
        font-size: 14px;
        color: var(--el-text-color-primary);
      }

      .status {
        font-size: 12px;
        color: var(--el-color-success);
      }
    }
  }

  .message-list {
    flex: 1;
    overflow-y: auto;
    padding: 10px;
    display: flex;
    flex-direction: column;
    gap: 16px;

    .message-item {
      display: flex;
      align-items: flex-end;
      gap: 10px;

      &.self {
        flex-direction: row-reverse;
      }

      .avatar-left,
      .avatar-right {
        flex-shrink: 0;
      }

      .content-wrapper {
        max-width: 60%;
        display: flex;
        flex-direction: column;

        .bubble {
          padding: 12px 16px;
          border-radius: 8px;
          background-color: var(--el-fill-color-light);

          .bubble-content {
            font-size: 14px;
            color: var(--el-text-color-primary);
            word-wrap: break-word;
          }

          .meta {
            display: flex;
            justify-content: space-between;
            margin-top: 6px;
            font-size: 12px;
            color: var(--el-text-color-secondary);

            .status {
              margin-left: 8px;
            }
          }
        }
      }
    }

    .empty-message {
      height: 100%;
      display: flex;
      align-items: center;
      justify-content: center;
    }
  }

  .input-area {
    display: flex;
    padding-top: 16px;
    border-top: 1px solid var(--el-border-color-light);

    :deep(.el-textarea__inner) {
      resize: none;
      border-radius: 8px;
      padding-right: 45px;
    }
  }
}

.conversation-info {
  p {
    margin-bottom: 10px;
    line-height: 1.5;

    strong {
      color: var(--el-text-color-primary);
    }
  }
}
</style>
