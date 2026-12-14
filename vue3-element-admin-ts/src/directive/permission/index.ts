import type { Directive, DirectiveBinding } from "vue";

import { ROLE_ROOT } from "@/constants";
import { useUserStore } from "@/store";
import { hasAnyAuth, hasWildcardAccess } from "@/utils/permission";

function applyPermDirective(el: HTMLElement, binding: DirectiveBinding) {
  const requiredPerms = binding.value;
  if (!requiredPerms || (typeof requiredPerms !== "string" && !Array.isArray(requiredPerms))) {
    throw new Error(
      "需要提供权限标识！例如：v-has-perm=\"'sys:user:add'\" 或 v-has-perm=\"['sys:user:add', 'sys:user:edit']\""
    );
  }

  const userInfo = useUserStore().userInfo;
  const roles = Array.isArray(userInfo.roles) ? userInfo.roles : [];
  const perms = Array.isArray(userInfo.perms) ? userInfo.perms : [];

  if (roles.length === 0 && perms.length === 0) {
    return;
  }

  const hasAuth = hasWildcardAccess(roles, perms) || hasAnyAuth(requiredPerms, perms);

  el.style.display = hasAuth ? "" : "none";
}

function applyRoleDirective(el: HTMLElement, binding: DirectiveBinding) {
  const requiredRoles = binding.value;
  if (!requiredRoles || (typeof requiredRoles !== "string" && !Array.isArray(requiredRoles))) {
    throw new Error(
      "需要提供角色标识！例如：v-has-role=\"'ADMIN'\" 或 v-has-role=\"['ADMIN', 'TEST']\""
    );
  }

  const userInfo = useUserStore().userInfo;
  const roles = Array.isArray(userInfo.roles) ? userInfo.roles : [];
  if (roles.length === 0) {
    return;
  }

  const hasAuth = roles.includes(ROLE_ROOT) || hasAnyAuth(requiredRoles, roles);

  el.style.display = hasAuth ? "" : "none";
}

/**
 * 按钮权限
 */
export const hasPerm: Directive = {
  mounted(el: HTMLElement, binding: DirectiveBinding) {
    applyPermDirective(el, binding);
  },
  updated(el: HTMLElement, binding: DirectiveBinding) {
    applyPermDirective(el, binding);
  },
};

/**
 * 角色权限指令
 */
export const hasRole: Directive = {
  mounted(el: HTMLElement, binding: DirectiveBinding) {
    applyRoleDirective(el, binding);
  },
  updated(el: HTMLElement, binding: DirectiveBinding) {
    applyRoleDirective(el, binding);
  },
};
