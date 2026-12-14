# vue3-element-admin-ts

This template should help get you started developing with Vue 3 in Vite.

## Recommended IDE Setup

[VSCode](https://code.visualstudio.com/) + [Volar](https://marketplace.visualstudio.com/items?itemName=Vue.volar) (and disable Vetur).

## Type Support for `.vue` Imports in TS

TypeScript cannot handle type information for `.vue` imports by default, so we replace the `tsc` CLI with `vue-tsc` for type checking. In editors, we need [Volar](https://marketplace.visualstudio.com/items?itemName=Vue.volar) to make the TypeScript language service aware of `.vue` types.

## Customize configuration

See [Vite Configuration Reference](https://vite.dev/config/).

## Project Setup

```sh
pnpm install
```

### Compile and Hot-Reload for Development

```sh
pnpm dev
```

### Type-Check, Compile and Minify for Production

```sh
pnpm build
```

### Lint with [ESLint](https://eslint.org/)

```sh
pnpm lint
```

## 创建项目 项目初始化

```
 pnpm create vue@latest                        

Vue.js - The Progressive JavaScript Framework

√ 请输入项目名称： ... vue3-element-admin-ts
√ 是否使用 TypeScript 语法？ ... 否 / 是
√ 是否启用 JSX 支持？ ... 否 / 是
√ 是否引入 Vue Router 进行单页面应用开发？ ... 否 / 是
√ 是否引入 Pinia 用于状态管理？ ... 否 / 是
√ 是否引入 Vitest 用于单元测试？ ... 否 / 是
√ 是否要引入一款端到端（End to End）测试工具？ » 不需要
√ 是否引入 ESLint 用于代码质量检测？ » 是
√ 是否引入 Prettier 用于代码格式化？ ... 否 / 是

正在初始化项目 D:\Projects\NodeProjects\vue3-element-admin-ts...

项目初始化完成，可执行以下命令：

  cd vue3-element-admin-ts
  pnpm install
  pnpm dev

```

当前 在 vite.config.ts 已经配置完成路径的别名 和tsconfig.json 里面需要注意 baseUrl的地此配置，毕竟在 paths里面路径映射，是相对于baseUrl的地址

## 安装按需导入的插件 unplugin

为了避免在多个页面重复引入 API 或 组件，由此而产生的自动导入插件来节省重复代码和提高开发效率。

如
插件 概念 自动导入对象
unplugin-auto-import 按需自动导入API ref，reactive,watch,computed 等API
unplugin-vue-components 按需自动导入组件 Element Plus 等三方库和指定目录下的自定义组件

```
pnpm install -D unplugin-auto-import unplugin-vue-components 
```

## 整合 SVG 图标

通过 vite-plugin-svg-icons 插件整合 Iconfont 第三方图标库实现本地图标

参考： vite-plugin-svg-icons 安装文档

## 整合 SCSS

一款CSS预处理语言，SCSS 是 Sass 3 引入新的语法，其语法完全兼容 CSS3，并且继承了 Sass 的强大功能。

## 整合 UnoCSS 目前没有生效

UnoCSS 是一个具有高性能且极具灵活性的即时原子化 CSS 引擎 。

参考：Vite 安装 UnoCSS 官方文档

## 整合 pinia

整合 Pinia
Pinia 是 Vue 的专属状态管理库，它允许你跨组件或页面共享状态。

参考：Pinia 官方文档  <https://pinia.vuejs.org/zh/getting-started.html>

## 环境变量

Vite 环境变量主要是为了区分开发、测试、生产等环境的变量

参考： Vite 环境变量配置官方文档 <https://cn.vitejs.dev/guide/env-and-mode.html>

## 反向代理解决跨域

跨域原理

浏览器同源策略: 协议、域名和端口都相同是同源，浏览器会限制非同源请求读取响应结果。

本地开发环境通过 Vite 配置反向代理解决浏览器跨域问题，生产环境则是通过 nginx 配置反向代理 。

vite.config.ts 配置代理

## 整合 Axios

Axios 基于promise可以用于浏览器和node.js的网络请求库

参考： Axios 官方文档 <https://www.axios-http.cn/docs/intro>

## 制作主布局 layout

在app.vue里面设置主路由的router-view 在  src\layout\index.vue 设置管理页面的子路由和子路由页面

路由规则示例代码如下：

```
{
    path: '/login',
    component: () => import('@/views/login/index.vue'),
    meta: { hidden: true }
  },

  {
    path: '/',
    component: Layout,
    redirect: '/dashboard',
    children: [
      {
        path: 'dashboard',
        component: () => import('@/views/dashboard/index.vue'),
        name: 'Dashboard',
        meta: { title: 'dashboard', icon: 'homepage', affix: true }
      },
      {
        path: 'userManage',
        component: () => import('@/views/system/user.vue'),
        name: 'userManage',
        meta: { title: 'userManage', icon: 'homepage', affix: true }
      },
    ]
  }
```

其中 Layout的vue代码如下

```vue
<!-- src\layout\AppLayout.vue -->
<template>
  <el-container>
      <el-aside width="200px"> Aside </el-aside>
      <el-container>
          <el-header>Header</el-header>
          <el-main>
              <!-- 子路由出口 -->
              <router-view />
          </el-main>
      </el-container>
  </el-container>
</template>

<script setup lang="ts"></script>

<style scoped lang="scss">
.el-container {
  height: 100vh;
  width: 100%;
}

.el-header {
  background-color: #b3c0d1;
}

.el-aside {
  width: auto;
  background-color: #304156;
}

.el-main {
  background-color: #e9eef3;
}
</style>

```

## 设置 NavBar 包括 面包屑 用户个人信息展示

src\components\Breadcrumb 面包屑
src\components\Hamburger 汉堡
src\components\SizeSelect 大小选择

## Mock

本来计划先写tagsview的内容，因为tagsview需要操作pinia和路由还有权限相关的内容，所以现在我们先把数据模拟的事情先做完成。

参考：<https://vite-plugin-mock-dev-server.netlify.app/guide/introduce> 和 <https://gitee.com/youlaiorg/vue3-element-admin/tree/master/mock>

引用mock


## Layout

完成基础版本的 layout
参考 https://blog.csdn.net/weixin_45574675/article/details/132208527 

## 制作丰富的layout

参考  https://gitee.com/youlaiorg/vue3-element-admin.git 只保留 layout left的形式制作