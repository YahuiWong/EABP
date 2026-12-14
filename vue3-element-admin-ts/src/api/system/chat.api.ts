import request from "@/utils/request";

const CHAT_BASE_URL = "/api/app/chat-management";

const ChatAPI = {
  // 发送消息
  sendMessage(data: SendMessageInput) {
    return request<any, MessageVO>({
      url: `${CHAT_BASE_URL}/send-message`,
      method: "post",
      data,
    });
  },

  // 获取会话列表
  getConversations(params?: ConversationQuery) {
    return request<any, PagedResult<ConversationVO>>({
      url: `${CHAT_BASE_URL}/conversations`,
      method: "get",
      params,
    });
  },

  // 获取消息历史
  getMessageHistory(conversationId: string, params?: MessageHistoryQuery) {
    return request<any, PagedResult<MessageVO>>({
      url: `${CHAT_BASE_URL}/message-history`,
      method: "get",
      params: { ...params, conversationId },
    });
  },

  // 标记消息为已读
  markAsRead(data: MarkAsReadInput) {
    return request<any, void>({
      url: `${CHAT_BASE_URL}/mark-read`,
      method: "post",
      data,
    });
  },

  // 获取未读消息数量
  getUnreadCount(conversationId?: string) {
    return request<any, number>({
      url: `${CHAT_BASE_URL}/unread-count`,
      method: "get",
      params: conversationId ? { conversationId } : undefined,
    });
  },

  // 获取在线用户列表
  getOnlineUsers() {
    return request<any, OnlineUserVO[]>({
      url: `${CHAT_BASE_URL}/online-users`,
      method: "get",
    });
  },

  // 创建会话
  createConversation(data: CreateConversationInput) {
    return request<any, ConversationVO>({
      url: `${CHAT_BASE_URL}/conversation`,
      method: "post",
      data,
    });
  },
};

export default ChatAPI;

// 输入输出类型定义
export interface SendMessageInput {
  conversationId: string;
  type?: string;
  content: string;
  attachmentUrl?: string;
}

export interface MessageVO {
  id: string;
  conversationId: string;
  senderId: string;
  type: string;
  content: string;
  attachmentUrl?: string;
  status: string;
  creationTime: string;
}

export interface ConversationVO {
  id: string;
  type: string;
  name: string;
  description?: string;
  lastMessageTime?: string;
  lastMessageContent?: string;
  unreadCount: number;
  creationTime: string;
}

export interface ConversationQuery {
  type?: string;
  skipCount?: number;
  maxResultCount?: number;
}

export interface MessageHistoryQuery {
  startTime?: string;
  endTime?: string;
  skipCount?: number;
  maxResultCount?: number;
}

export interface MarkAsReadInput {
  conversationId: string;
  messageIds?: string[];
}

export interface OnlineUserVO {
  connectionId?: string;
  userId?: string;
  username?: string;
  tenantId?: string;
  roles: string[];
  lastActivityTime: string;
}

export interface PagedResult<T> {
  total: number;
  items: T[];
}

export interface CreateConversationInput {
  type: string;
  name: string;
  description?: string;
  members?: string[];
}
