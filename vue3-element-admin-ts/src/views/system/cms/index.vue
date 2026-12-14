<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form :inline="true">
        <el-form-item label="关键字">
          <el-input v-model="query.keyword" placeholder="标题/名称/Slug/作者/Key" clearable />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="loadList">查询</el-button>
          <el-button icon="refresh" @click="handleReset">重置</el-button>
          <el-button type="success" icon="plus" :disabled="activeTab === 'ratings'" @click="openDialog()">新增{{ currentConfig.label }}</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <el-tabs v-model="activeTab" @tab-change="handleTabChange">
        <el-tab-pane v-for="item in cmsConfigs" :key="item.key" :label="item.label" :name="item.key" />
      </el-tabs>

      <el-alert
        v-if="activeTab === 'templates'"
        type="info"
        show-icon
        :closable="false"
        title="模板支持布局嵌套、样例模型和数据集绑定，渲染预览会直接调用后端缓存与渲染契约。"
        class="cms-alert"
      />
      <el-alert
        v-if="activeTab === 'datasets'"
        type="info"
        show-icon
        :closable="false"
        title="数据集定义限定来源和字段，预览结果用于模板调试和前台展示契约校验。"
        class="cms-alert"
      />
      <el-alert
        v-if="activeTab === 'comments'"
        type="warning"
        show-icon
        :closable="false"
        title="站点评论默认进入待审核状态，只有审核通过后才会在 CMS 站点公开显示。"
        class="cms-alert"
      />

      <el-table v-loading="loading" :data="rows" border>
        <el-table-column
          v-for="column in currentConfig.columns"
          :key="column.prop"
          :prop="column.prop"
          :label="column.label"
          :min-width="column.minWidth"
          :width="column.width"
          show-overflow-tooltip
        >
          <template #default="scope">
            <template v-if="column.type === 'boolean'">
              <el-tag :type="scope.row[column.prop] ? 'success' : 'info'">
                {{ scope.row[column.prop] ? "是" : "否" }}
              </el-tag>
            </template>
            <template v-else-if="column.type === 'status'">
              <el-tag :type="statusTagType(scope.row[column.prop])">{{ statusLabel(scope.row[column.prop]) }}</el-tag>
            </template>
            <template v-else-if="column.type === 'entityType'">
              {{ entityTypeLabel(scope.row[column.prop]) }}
            </template>
            <template v-else-if="column.type === 'templateType'">
              {{ templateTypeLabel(scope.row[column.prop]) }}
            </template>
            <template v-else-if="column.type === 'datasetSourceType'">
              {{ datasetSourceTypeLabel(scope.row[column.prop]) }}
            </template>
            <template v-else-if="column.type === 'list'">
              <span>{{ formatListCell(scope.row[column.prop]) }}</span>
            </template>
            <template v-else>
              {{ formatCell(scope.row[column.prop]) }}
            </template>
          </template>
        </el-table-column>

        <el-table-column label="操作" :width="actionColumnWidth" fixed="right">
          <template #default="scope">
            <el-button
              v-for="action in resolveRowActions(scope.row)"
              :key="action.key"
              :type="action.type"
              link
              size="small"
              @click="action.handler()"
            >
              {{ action.label }}
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <pagination
        v-if="total > 0"
        v-model:total="total"
        v-model:page="query.skipCount"
        v-model:limit="query.maxResultCount"
        @pagination="loadList"
      />
    </el-card>

    <el-dialog v-model="dialog.visible" :title="dialog.title" :width="dialogWidth" @close="resetDialog">
      <el-form ref="formRef" :model="formData" :rules="formRules" label-width="120px">
        <el-form-item v-for="field in currentConfig.fields" :key="field.prop" :label="field.label" :prop="field.prop">
          <el-switch v-if="field.type === 'boolean'" v-model="formData[field.prop]" />
          <el-input-number
            v-else-if="field.type === 'number'"
            v-model="formData[field.prop]"
            :min="field.min ?? 0"
            style="width: 100%"
          />
          <el-select
            v-else-if="field.type === 'select'"
            v-model="formData[field.prop]"
            clearable
            filterable
            style="width: 100%"
            :placeholder="field.placeholder"
          >
            <el-option
              v-for="option in resolveFieldOptions(field)"
              :key="`${field.prop}-${option.value}`"
              :label="option.label"
              :value="option.value"
            />
          </el-select>
          <el-select
            v-else-if="field.type === 'multi-select'"
            v-model="formData[field.prop]"
            multiple
            collapse-tags
            collapse-tags-tooltip
            clearable
            filterable
            style="width: 100%"
            :placeholder="field.placeholder"
          >
            <el-option
              v-for="option in resolveFieldOptions(field)"
              :key="`${field.prop}-${option.value}`"
              :label="option.label"
              :value="option.value"
            />
          </el-select>
          <simple-rich-text-editor v-else-if="field.type === 'richtext'" v-model="formData[field.prop]" />
          <el-input
            v-else
            v-model="formData[field.prop]"
            :type="field.type === 'textarea' ? 'textarea' : 'text'"
            :rows="field.type === 'textarea' ? field.rows ?? 4 : undefined"
            :placeholder="field.placeholder"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitDialog">保存</el-button>
        <el-button @click="resetDialog">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="templatePreview.visible" title="模板渲染预览" width="1000px" @close="resetTemplatePreview">
      <el-descriptions :column="3" border class="cms-preview-meta">
        <el-descriptions-item label="模板 Key">{{ templatePreview.data?.templateKey || '-' }}</el-descriptions-item>
        <el-descriptions-item label="缓存命中">{{ templatePreview.data?.usedCache ? '是' : '否' }}</el-descriptions-item>
        <el-descriptions-item label="绑定数据集">{{ formatListCell(templatePreview.data?.datasetKeys) }}</el-descriptions-item>
      </el-descriptions>
      <div class="cms-preview-panel">
        <div class="cms-preview-panel__title">渲染 HTML</div>
        <div class="cms-preview-panel__body" v-html="templatePreview.data?.content || ''"></div>
      </div>
      <el-input :model-value="templatePreview.data?.content || ''" type="textarea" :rows="12" readonly />
    </el-dialog>

    <el-dialog v-model="datasetPreview.visible" title="数据集预览" width="1000px" @close="resetDatasetPreview">
      <el-descriptions :column="3" border class="cms-preview-meta">
        <el-descriptions-item label="数据集 Key">{{ datasetPreview.data?.datasetKey || '-' }}</el-descriptions-item>
        <el-descriptions-item label="来源">{{ datasetSourceTypeLabel(datasetPreview.data?.sourceType) }}</el-descriptions-item>
        <el-descriptions-item label="总数">{{ datasetPreview.data?.totalCount ?? 0 }}</el-descriptions-item>
      </el-descriptions>
      <el-table :data="datasetPreview.data?.items || []" border max-height="480">
        <el-table-column
          v-for="column in datasetPreview.data?.columns || []"
          :key="column"
          :prop="column"
          :label="column"
          min-width="140"
          show-overflow-tooltip
        />
      </el-table>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import CmsAPI, { type CmsDatasetPreviewVO, type CmsQuery, type CmsTemplateRenderVO } from "@/api/system/cms.api";
import SimpleRichTextEditor from "@/components/Cms/SimpleRichTextEditor.vue";
import { ElMessage, ElMessageBox, type FormInstance, type FormRules } from "element-plus";
import { computed, reactive, ref } from "vue";

defineOptions({
  name: "CmsManagement",
  inheritAttrs: false,
});

type CmsEntityKey =
  | "categories"
  | "pages"
  | "blogs"
  | "blog-posts"
  | "templates"
  | "datasets"
  | "menu-items"
  | "comments"
  | "ratings"
  | "tags"
  | "media";
type CmsFieldType = "text" | "textarea" | "boolean" | "number" | "select" | "multi-select" | "richtext";
type CmsColumnType = "boolean" | "status" | "entityType" | "templateType" | "datasetSourceType" | "list";

type SelectOption = {
  label: string;
  value: string | number;
};

type RowAction = {
  key: string;
  label: string;
  type: "primary" | "success" | "warning" | "danger" | "info";
  handler: () => void | Promise<void>;
};

interface CmsColumnConfig {
  prop: string;
  label: string;
  minWidth?: number;
  width?: number;
  type?: CmsColumnType;
}

interface CmsFieldConfig {
  prop: string;
  label: string;
  type: CmsFieldType;
  required?: boolean;
  min?: number;
  rows?: number;
  defaultValue?: unknown;
  placeholder?: string;
  optionsKey?: string;
}

interface CmsEntityConfig {
  key: CmsEntityKey;
  label: string;
  columns: CmsColumnConfig[];
  fields: CmsFieldConfig[];
  list: (query: CmsQuery) => Promise<PageResult<Record<string, any>[]>>;
  detail: (id: string) => Promise<Record<string, any>>;
  create: (data: Record<string, any>) => Promise<unknown>;
  update: (id: string, data: Record<string, any>) => Promise<unknown>;
  remove: (id: string) => Promise<unknown>;
}

const statusOptions: SelectOption[] = [
  { label: "草稿", value: 0 },
  { label: "已发布", value: 1 },
  { label: "已归档", value: 2 },
];

const entityTypeOptions: SelectOption[] = [
  { label: "页面", value: "page" },
  { label: "文章", value: "blog-post" },
];

const templateTypeOptions: SelectOption[] = [
  { label: "页面模板", value: "page" },
  { label: "布局模板", value: "layout" },
  { label: "区块模板", value: "block" },
  { label: "片段模板", value: "partial" },
];

const datasetSourceTypeOptions: SelectOption[] = [
  { label: "页面", value: "page" },
  { label: "文章", value: "blog-post" },
  { label: "分类", value: "category" },
  { label: "标签", value: "tag" },
  { label: "媒体", value: "media" },
];

const cmsConfigs: CmsEntityConfig[] = [
  {
    key: "categories",
    label: "分类",
    columns: [
      { prop: "name", label: "名称", minWidth: 160 },
      { prop: "slug", label: "Slug", minWidth: 160 },
      { prop: "entityType", label: "实体类型", minWidth: 120, type: "entityType" },
      { prop: "sort", label: "排序", width: 90 },
      { prop: "isEnabled", label: "启用", width: 90, type: "boolean" },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "entityType", label: "实体类型", type: "select", required: true, optionsKey: "entityTypes", defaultValue: "page" },
      { prop: "parentId", label: "父分类", type: "select", optionsKey: "parentCategories", placeholder: "可空" },
      { prop: "name", label: "名称", type: "text", required: true },
      { prop: "slug", label: "Slug", type: "text", required: true },
      { prop: "description", label: "描述", type: "textarea" },
      { prop: "sort", label: "排序", type: "number", required: true, min: 0, defaultValue: 0 },
      { prop: "isEnabled", label: "是否启用", type: "boolean", defaultValue: true },
    ],
    list: (search) => CmsAPI.getCategoryList(search),
    detail: (id) => CmsAPI.getCategory(id),
    create: (data) => CmsAPI.createCategory(data),
    update: (id, data) => CmsAPI.updateCategory(id, data),
    remove: (id) => CmsAPI.deleteCategory(id),
  },
  {
    key: "pages",
    label: "页面",
    columns: [
      { prop: "title", label: "标题", minWidth: 180 },
      { prop: "slug", label: "Slug", minWidth: 180 },
      { prop: "categoryName", label: "分类", minWidth: 140 },
      { prop: "status", label: "状态", width: 100, type: "status" },
      { prop: "publishedTime", label: "发布时间", minWidth: 180 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "title", label: "标题", type: "text", required: true },
      { prop: "slug", label: "Slug", type: "text", required: true },
      { prop: "categoryId", label: "分类", type: "select", optionsKey: "pageCategories", placeholder: "可空" },
      { prop: "excerpt", label: "摘要", type: "textarea" },
      { prop: "coverImageUrl", label: "封面图", type: "text", placeholder: "https://" },
      { prop: "tagIds", label: "标签", type: "multi-select", optionsKey: "tags", defaultValue: [] },
      { prop: "mediaIds", label: "媒体", type: "multi-select", optionsKey: "media", defaultValue: [] },
      { prop: "status", label: "状态", type: "select", required: true, optionsKey: "status", defaultValue: 0 },
      { prop: "content", label: "内容", type: "richtext", required: true },
    ],
    list: (search) => CmsAPI.getPageList(search),
    detail: (id) => CmsAPI.getPage(id),
    create: (data) => CmsAPI.createPage(data),
    update: (id, data) => CmsAPI.updatePage(id, data),
    remove: (id) => CmsAPI.deletePage(id),
  },
  {
    key: "blogs",
    label: "博客",
    columns: [
      { prop: "name", label: "名称", minWidth: 180 },
      { prop: "slug", label: "Slug", minWidth: 180 },
      { prop: "isActive", label: "启用", width: 90, type: "boolean" },
      { prop: "description", label: "描述", minWidth: 220 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "name", label: "名称", type: "text", required: true },
      { prop: "slug", label: "Slug", type: "text", required: true },
      { prop: "description", label: "描述", type: "textarea" },
      { prop: "isActive", label: "是否启用", type: "boolean", defaultValue: true },
    ],
    list: (search) => CmsAPI.getBlogList(search),
    detail: (id) => CmsAPI.getBlog(id),
    create: (data) => CmsAPI.createBlog(data),
    update: (id, data) => CmsAPI.updateBlog(id, data),
    remove: (id) => CmsAPI.deleteBlog(id),
  },
  {
    key: "blog-posts",
    label: "文章",
    columns: [
      { prop: "title", label: "标题", minWidth: 180 },
      { prop: "blogName", label: "博客", minWidth: 160 },
      { prop: "categoryName", label: "分类", minWidth: 140 },
      { prop: "status", label: "状态", width: 100, type: "status" },
      { prop: "publishedTime", label: "发布时间", minWidth: 180 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "blogId", label: "博客", type: "select", required: true, optionsKey: "blogs" },
      { prop: "title", label: "标题", type: "text", required: true },
      { prop: "slug", label: "Slug", type: "text", required: true },
      { prop: "categoryId", label: "分类", type: "select", optionsKey: "postCategories", placeholder: "可空" },
      { prop: "excerpt", label: "摘要", type: "textarea" },
      { prop: "coverImageUrl", label: "封面图", type: "text", placeholder: "https://" },
      { prop: "tagIds", label: "标签", type: "multi-select", optionsKey: "tags", defaultValue: [] },
      { prop: "mediaIds", label: "媒体", type: "multi-select", optionsKey: "media", defaultValue: [] },
      { prop: "status", label: "状态", type: "select", required: true, optionsKey: "status", defaultValue: 0 },
      { prop: "content", label: "内容", type: "richtext", required: true },
    ],
    list: (search) => CmsAPI.getBlogPostList(search),
    detail: (id) => CmsAPI.getBlogPost(id),
    create: (data) => CmsAPI.createBlogPost(data),
    update: (id, data) => CmsAPI.updateBlogPost(id, data),
    remove: (id) => CmsAPI.deleteBlogPost(id),
  },
  {
    key: "templates",
    label: "模板",
    columns: [
      { prop: "name", label: "名称", minWidth: 160 },
      { prop: "key", label: "Key", minWidth: 160 },
      { prop: "templateType", label: "类型", width: 120, type: "templateType" },
      { prop: "layoutKey", label: "布局模板", minWidth: 160 },
      { prop: "datasetKeys", label: "绑定数据集", minWidth: 220, type: "list" },
      { prop: "cacheSeconds", label: "缓存秒数", width: 110 },
      { prop: "isEnabled", label: "启用", width: 90, type: "boolean" },
      { prop: "isDefault", label: "默认", width: 90, type: "boolean" },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "name", label: "名称", type: "text", required: true },
      { prop: "key", label: "Key", type: "text", required: true },
      { prop: "templateType", label: "模板类型", type: "select", required: true, optionsKey: "templateTypes", defaultValue: "page" },
      { prop: "layoutKey", label: "布局模板", type: "select", optionsKey: "templateLayouts", placeholder: "仅 page/block/partial 可选" },
      { prop: "datasetKeys", label: "绑定数据集", type: "multi-select", optionsKey: "datasets" },
      { prop: "cacheSeconds", label: "缓存秒数", type: "number", required: true, min: 0, defaultValue: 0 },
      { prop: "engine", label: "渲染引擎", type: "text", required: true, defaultValue: "simple-html" },
      { prop: "allowedVariablesText", label: "允许变量", type: "textarea", rows: 3, placeholder: "按逗号或换行输入，例如 title,content,datasets.latest.count" },
      { prop: "sampleModelJson", label: "样例模型 JSON", type: "textarea", rows: 6, placeholder: '{"title":"Hello","content":"<p>Body</p>"}' },
      { prop: "description", label: "描述", type: "textarea", rows: 3 },
      { prop: "content", label: "模板内容", type: "textarea", required: true, rows: 12, placeholder: '<article><h1>{{ title }}</h1>{{ content }}</article>' },
      { prop: "isEnabled", label: "是否启用", type: "boolean", defaultValue: true },
      { prop: "isDefault", label: "默认模板", type: "boolean", defaultValue: false },
    ],
    list: (search) => CmsAPI.getTemplateList(search),
    detail: (id) => CmsAPI.getTemplate(id),
    create: (data) => CmsAPI.createTemplate(data),
    update: (id, data) => CmsAPI.updateTemplate(id, data),
    remove: (id) => CmsAPI.deleteTemplate(id),
  },
  {
    key: "datasets",
    label: "数据集",
    columns: [
      { prop: "name", label: "名称", minWidth: 160 },
      { prop: "key", label: "Key", minWidth: 160 },
      { prop: "sourceType", label: "来源", width: 130, type: "datasetSourceType" },
      { prop: "fields", label: "字段", minWidth: 220, type: "list" },
      { prop: "maxResultCount", label: "条数", width: 90 },
      { prop: "isEnabled", label: "启用", width: 90, type: "boolean" },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "name", label: "名称", type: "text", required: true },
      { prop: "key", label: "Key", type: "text", required: true },
      { prop: "sourceType", label: "来源类型", type: "select", required: true, optionsKey: "datasetSourceTypes", defaultValue: "page" },
      { prop: "maxResultCount", label: "最大条数", type: "number", required: true, min: 1, defaultValue: 10 },
      { prop: "fieldsText", label: "字段列表", type: "textarea", required: true, rows: 4, placeholder: "按逗号或换行输入，例如 title,slug,status" },
      { prop: "filtersJson", label: "过滤条件 JSON", type: "textarea", rows: 5, placeholder: '{"status":"1","keyword":"home"}' },
      { prop: "description", label: "描述", type: "textarea", rows: 3 },
      { prop: "isEnabled", label: "是否启用", type: "boolean", defaultValue: true },
    ],
    list: (search) => CmsAPI.getDatasetList(search),
    detail: (id) => CmsAPI.getDataset(id),
    create: (data) => CmsAPI.createDataset(data),
    update: (id, data) => CmsAPI.updateDataset(id, data),
    remove: (id) => CmsAPI.deleteDataset(id),
  },
  {
    key: "menu-items",
    label: "菜单项",
    columns: [
      { prop: "name", label: "名称", minWidth: 160 },
      { prop: "url", label: "URL", minWidth: 220 },
      { prop: "parentId", label: "父级ID", minWidth: 220 },
      { prop: "order", label: "排序", width: 90 },
      { prop: "isEnabled", label: "启用", width: 90, type: "boolean" },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "parentId", label: "父级ID", type: "text", placeholder: "可空" },
      { prop: "name", label: "名称", type: "text", required: true },
      { prop: "url", label: "URL", type: "text", required: true },
      { prop: "order", label: "排序", type: "number", required: true, min: 0, defaultValue: 0 },
      { prop: "isEnabled", label: "是否启用", type: "boolean", defaultValue: true },
    ],
    list: (search) => CmsAPI.getMenuItemList(search),
    detail: (id) => CmsAPI.getMenuItem(id),
    create: (data) => CmsAPI.createMenuItem(data),
    update: (id, data) => CmsAPI.updateMenuItem(id, data),
    remove: (id) => CmsAPI.deleteMenuItem(id),
  },
  {
    key: "comments",
    label: "评论",
    columns: [
      { prop: "entityType", label: "实体类型", minWidth: 120, type: "entityType" },
      { prop: "author", label: "作者", minWidth: 140 },
      { prop: "email", label: "邮箱", minWidth: 180 },
      { prop: "entityId", label: "实体ID", minWidth: 220 },
      { prop: "isApproved", label: "审核", width: 90, type: "boolean" },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "entityType", label: "实体类型", type: "select", required: true, optionsKey: "entityTypes", defaultValue: "page" },
      { prop: "entityId", label: "实体ID", type: "text", required: true, placeholder: "请输入实体 Guid" },
      { prop: "memberId", label: "会员ID", type: "text", placeholder: "可空" },
      { prop: "parentId", label: "父评论ID", type: "text", placeholder: "可空" },
      { prop: "author", label: "作者", type: "text", required: true },
      { prop: "email", label: "邮箱", type: "text", placeholder: "可空" },
      { prop: "content", label: "内容", type: "textarea", required: true },
      { prop: "isApproved", label: "是否审核通过", type: "boolean", defaultValue: false },
    ],
    list: (search) => CmsAPI.getCommentList(search),
    detail: (id) => CmsAPI.getComment(id),
    create: (data) => CmsAPI.createComment(data),
    update: (id, data) => CmsAPI.updateComment(id, data),
    remove: (id) => CmsAPI.deleteComment(id),
  },
  {
    key: "ratings",
    label: "评分",
    columns: [
      { prop: "entityType", label: "实体类型", minWidth: 120, type: "entityType" },
      { prop: "entityId", label: "实体ID", minWidth: 220 },
      { prop: "memberId", label: "会员ID", minWidth: 220 },
      { prop: "score", label: "评分", width: 90 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "entityType", label: "实体类型", type: "select", required: true, optionsKey: "entityTypes", defaultValue: "page" },
      { prop: "entityId", label: "实体ID", type: "text", required: true, placeholder: "请输入实体 Guid" },
      { prop: "memberId", label: "会员ID", type: "text", placeholder: "可空" },
      { prop: "score", label: "评分", type: "number", required: true, min: 1, defaultValue: 5 },
    ],
    list: (search) => CmsAPI.getRatingList(search),
    detail: (id) => CmsAPI.getRating(id),
    create: (_data) => Promise.reject(new Error("评分仅支持编辑已存在记录")),
    update: (id, data) => CmsAPI.updateRating(id, data),
    remove: (id) => CmsAPI.deleteRating(id),
  },
  {
    key: "members",
    label: "会员",
    columns: [
      { prop: "displayName", label: "显示名", minWidth: 160 },
      { prop: "email", label: "邮箱", minWidth: 220 },
      { prop: "isActive", label: "启用", width: 90, type: "boolean" },
      { prop: "lastInteractionTime", label: "最近互动", minWidth: 180 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "displayName", label: "显示名", type: "text", required: true },
      { prop: "email", label: "邮箱", type: "text", required: true },
      { prop: "isActive", label: "是否启用", type: "boolean", defaultValue: true },
    ],
    list: (search) => CmsAPI.getMemberList(search),
    detail: (id) => CmsAPI.getMember(id),
    create: (data) => CmsAPI.createMember(data),
    update: (id, data) => CmsAPI.updateMember(id, data),
    remove: (id) => CmsAPI.deleteMember(id),
  },
  {
    key: "tags",
    label: "标签",
    columns: [
      { prop: "name", label: "名称", minWidth: 180 },
      { prop: "slug", label: "Slug", minWidth: 180 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "name", label: "名称", type: "text", required: true },
      { prop: "slug", label: "Slug", type: "text", required: true },
    ],
    list: (search) => CmsAPI.getTagList(search),
    detail: (id) => CmsAPI.getTag(id),
    create: (data) => CmsAPI.createTag(data),
    update: (id, data) => CmsAPI.updateTag(id, data),
    remove: (id) => CmsAPI.deleteTag(id),
  },
  {
    key: "media",
    label: "媒体",
    columns: [
      { prop: "fileName", label: "文件名", minWidth: 180 },
      { prop: "blobName", label: "对象名", minWidth: 180 },
      { prop: "mimeType", label: "类型", minWidth: 160 },
      { prop: "size", label: "大小", width: 120 },
      { prop: "creationTime", label: "创建时间", minWidth: 180 },
    ],
    fields: [
      { prop: "fileName", label: "文件名", type: "text", required: true },
      { prop: "blobName", label: "对象名", type: "text", required: true },
      { prop: "mimeType", label: "MIME", type: "text", required: true },
      { prop: "size", label: "大小", type: "number", required: true, min: 0, defaultValue: 0 },
    ],
    list: (search) => CmsAPI.getMediaList(search),
    detail: (id) => CmsAPI.getMedia(id),
    create: (data) => CmsAPI.createMedia(data),
    update: (id, data) => CmsAPI.updateMedia(id, data),
    remove: (id) => CmsAPI.deleteMedia(id),
  },
];

const activeTab = ref<CmsEntityKey>("pages");
const loading = ref(false);
const total = ref(0);
const rows = ref<Record<string, any>[]>([]);
const formRef = ref<FormInstance>();
const query = reactive<CmsQuery>({
  keyword: "",
  skipCount: 1,
  maxResultCount: 10,
});
const dialog = reactive({
  visible: false,
  title: "",
  id: "",
});
const formData = reactive<Record<string, any>>({});
const optionState = reactive({
  blogs: [] as SelectOption[],
  tags: [] as SelectOption[],
  media: [] as SelectOption[],
  pageCategories: [] as SelectOption[],
  postCategories: [] as SelectOption[],
  allCategories: [] as Array<{ id: string; name: string; entityType: string }>,
  templates: [] as Array<{ id: string; name: string; key: string; templateType: string }>,
  datasets: [] as Array<{ id: string; name: string; key: string }>,
});
const templatePreview = reactive<{ visible: boolean; data?: CmsTemplateRenderVO }>({
  visible: false,
  data: undefined,
});
const datasetPreview = reactive<{ visible: boolean; data?: CmsDatasetPreviewVO }>({
  visible: false,
  data: undefined,
});

const currentConfig = computed(() => cmsConfigs.find((item) => item.key === activeTab.value) ?? cmsConfigs[0]);
const actionColumnWidth = computed(() => {
  if (activeTab.value === "templates" || activeTab.value === "datasets") {
    return 320;
  }
  if (activeTab.value === "pages" || activeTab.value === "blog-posts") {
    return 360;
  }
  if (activeTab.value === "comments") {
    return 300;
  }
  if (activeTab.value === "ratings") {
    return 180;
  }
  return 220;
});
const dialogWidth = computed(() => {
  if (activeTab.value === "templates") {
    return "1040px";
  }
  if (activeTab.value === "pages" || activeTab.value === "blog-posts") {
    return "960px";
  }
  return "860px";
});

const formRules = computed<FormRules>(() => {
  const rules: FormRules = {};
  for (const field of currentConfig.value.fields) {
    if (!field.required) {
      continue;
    }
    rules[field.prop] = [
      {
        required: true,
        message: `请输入${field.label}`,
        trigger: field.type === "select" || field.type === "multi-select" ? "change" : "blur",
      },
    ];
  }
  return rules;
});

function buildDefaultForm() {
  const data: Record<string, any> = {};
  for (const field of currentConfig.value.fields) {
    if (Array.isArray(field.defaultValue)) {
      data[field.prop] = [...field.defaultValue];
      continue;
    }
    if (field.type === "multi-select") {
      data[field.prop] = Array.isArray(field.defaultValue) ? [...field.defaultValue] : [];
      continue;
    }
    data[field.prop] = field.defaultValue ?? (field.type === "boolean" ? false : "");
  }

  if (activeTab.value === "categories") {
    data.entityType ||= "page";
  }
  if (activeTab.value === "pages" || activeTab.value === "blog-posts") {
    data.tagIds ||= [];
    data.mediaIds ||= [];
    data.status ??= 0;
    data.isPublished = false;
  }
  if (activeTab.value === "templates") {
    data.datasetKeys ||= [];
    data.allowedVariablesText ||= "";
    data.engine ||= "simple-html";
    data.templateType ||= "page";
  }
  if (activeTab.value === "datasets") {
    data.fieldsText ||= "";
    data.sourceType ||= "page";
    data.maxResultCount ||= 10;
  }
  if (activeTab.value === "comments" || activeTab.value === "ratings") {
    data.entityType ||= "page";
  }
  if (activeTab.value === "ratings") {
    data.score ||= 5;
  }
  return data;
}

function applyFormData(source: Record<string, any>) {
  const defaultData = buildDefaultForm();
  Object.keys(formData).forEach((key) => delete formData[key]);
  Object.assign(formData, defaultData, source);

  if (activeTab.value === "pages" || activeTab.value === "blog-posts") {
    formData.tagIds = Array.isArray(source.tagIds) ? [...source.tagIds] : [];
    formData.mediaIds = Array.isArray(source.mediaIds) ? [...source.mediaIds] : [];
    formData.status = source.status ?? defaultData.status;
    formData.isPublished = formData.status === 1;
  }
  if (activeTab.value === "templates") {
    formData.datasetKeys = Array.isArray(source.datasetKeys) ? [...source.datasetKeys] : [];
    formData.allowedVariablesText = Array.isArray(source.allowedVariables)
      ? source.allowedVariables.join("\n")
      : defaultData.allowedVariablesText;
  }
  if (activeTab.value === "datasets") {
    formData.fieldsText = Array.isArray(source.fields) ? source.fields.join("\n") : defaultData.fieldsText;
  }
}

async function loadReferenceData() {
  const baseQuery = { skipCount: 1, maxResultCount: 200 } as CmsQuery;
  const [blogs, tags, media, pageCategories, postCategories, templates, datasets] = await Promise.all([
    CmsAPI.getBlogList(baseQuery),
    CmsAPI.getTagList(baseQuery),
    CmsAPI.getMediaList(baseQuery),
    CmsAPI.getCategoryList({ ...baseQuery, entityType: "page" }),
    CmsAPI.getCategoryList({ ...baseQuery, entityType: "blog-post" }),
    CmsAPI.getTemplateList(baseQuery),
    CmsAPI.getDatasetList(baseQuery),
  ]);

  optionState.blogs = blogs.items.map((item) => ({ label: item.name, value: item.id }));
  optionState.tags = tags.items.map((item) => ({ label: item.name, value: item.id }));
  optionState.media = media.items.map((item) => ({ label: item.fileName, value: item.id }));
  optionState.pageCategories = pageCategories.items.map((item) => ({ label: item.name, value: item.id }));
  optionState.postCategories = postCategories.items.map((item) => ({ label: item.name, value: item.id }));
  optionState.allCategories = [...pageCategories.items, ...postCategories.items];
  optionState.templates = templates.items.map((item) => ({
    id: item.id,
    name: item.name,
    key: item.key,
    templateType: item.templateType,
  }));
  optionState.datasets = datasets.items.map((item) => ({
    id: item.id,
    name: item.name,
    key: item.key,
  }));
}

function resolveFieldOptions(field: CmsFieldConfig): SelectOption[] {
  switch (field.optionsKey) {
    case "status":
      return statusOptions;
    case "entityTypes":
      return entityTypeOptions;
    case "blogs":
      return optionState.blogs;
    case "tags":
      return optionState.tags;
    case "media":
      return optionState.media;
    case "pageCategories":
      return optionState.pageCategories;
    case "postCategories":
      return optionState.postCategories;
    case "parentCategories":
      return optionState.allCategories
        .filter((item) => item.entityType === formData.entityType && item.id !== dialog.id)
        .map((item) => ({ label: item.name, value: item.id }));
    case "templateTypes":
      return templateTypeOptions;
    case "templateLayouts":
      return optionState.templates
        .filter((item) => item.templateType === "layout" && item.id !== dialog.id)
        .map((item) => ({ label: `${item.name} (${item.key})`, value: item.key }));
    case "datasets":
      return optionState.datasets.map((item) => ({ label: `${item.name} (${item.key})`, value: item.key }));
    case "datasetSourceTypes":
      return datasetSourceTypeOptions;
    default:
      return [];
  }
}

function entityTypeLabel(value?: string) {
  return entityTypeOptions.find((item) => item.value === value)?.label ?? value ?? "-";
}

function templateTypeLabel(value?: string) {
  return templateTypeOptions.find((item) => item.value === value)?.label ?? value ?? "-";
}

function datasetSourceTypeLabel(value?: string) {
  return datasetSourceTypeOptions.find((item) => item.value === value)?.label ?? value ?? "-";
}

function statusLabel(value?: number) {
  return statusOptions.find((item) => item.value === value)?.label ?? "未知";
}

function statusTagType(value?: number) {
  if (value === 1) {
    return "success";
  }
  if (value === 2) {
    return "warning";
  }
  return "info";
}

function formatCell(value: unknown) {
  if (value === null || value === undefined || value === "") {
    return "-";
  }
  return String(value);
}

function formatListCell(value: unknown) {
  if (!Array.isArray(value) || value.length === 0) {
    return "-";
  }
  return value.join(", ");
}

function normalizeTextList(value: unknown) {
  if (typeof value !== "string") {
    return [] as string[];
  }
  return value
    .split(/[\n,]/)
    .map((item) => item.trim())
    .filter(Boolean);
}

async function loadList() {
  loading.value = true;
  try {
    const result = await currentConfig.value.list({ ...query });
    rows.value = result.items;
    total.value = result.totalCount;
  } finally {
    loading.value = false;
  }
}

async function handleTabChange() {
  query.keyword = "";
  query.skipCount = 1;
  resetTemplatePreview();
  resetDatasetPreview();
  await loadReferenceData();
  applyFormData(buildDefaultForm());
  await loadList();
}

async function openDialog(row?: Record<string, any>) {
  await loadReferenceData();
  dialog.visible = true;
  dialog.id = row?.id ?? "";
  dialog.title = `${row?.id ? "编辑" : "新增"}${currentConfig.value.label}`;
  if (!row?.id) {
    applyFormData(buildDefaultForm());
    return;
  }

  const detail = await currentConfig.value.detail(row.id);
  applyFormData(detail ?? row);
}

function resetDialog() {
  dialog.visible = false;
  dialog.id = "";
  dialog.title = "";
  applyFormData(buildDefaultForm());
  formRef.value?.clearValidate();
}

function resetTemplatePreview() {
  templatePreview.visible = false;
  templatePreview.data = undefined;
}

function resetDatasetPreview() {
  datasetPreview.visible = false;
  datasetPreview.data = undefined;
}

function normalizePayload() {
  const payload = { ...formData };

  if (activeTab.value === "pages" || activeTab.value === "blog-posts") {
    payload.status = Number(payload.status ?? 0);
    payload.isPublished = payload.status === 1;
    payload.tagIds = Array.isArray(payload.tagIds) ? payload.tagIds : [];
    payload.mediaIds = Array.isArray(payload.mediaIds) ? payload.mediaIds : [];
    payload.contentJson = JSON.stringify({ type: "html", html: payload.content ?? "" });
  }
  if (activeTab.value === "categories" && !payload.parentId) {
    payload.parentId = undefined;
  }
  if (activeTab.value === "templates") {
    payload.cacheSeconds = Number(payload.cacheSeconds ?? 0);
    payload.datasetKeys = Array.isArray(payload.datasetKeys) ? payload.datasetKeys : [];
    payload.allowedVariables = normalizeTextList(payload.allowedVariablesText);
    payload.layoutKey = payload.layoutKey || undefined;
    delete payload.allowedVariablesText;
  }
  if (activeTab.value === "datasets") {
    payload.maxResultCount = Number(payload.maxResultCount ?? 10);
    payload.fields = normalizeTextList(payload.fieldsText);
    payload.filtersJson = payload.filtersJson?.trim() || undefined;
    delete payload.fieldsText;
  }
  if (activeTab.value === "comments") {
    payload.memberId = payload.memberId?.trim() || undefined;
    payload.parentId = payload.parentId?.trim() || undefined;
    payload.email = payload.email?.trim() || undefined;
  }
  if (activeTab.value === "ratings") {
    payload.memberId = payload.memberId?.trim() || undefined;
    payload.score = Number(payload.score ?? 5);
  }
  return payload;
}

async function submitDialog() {
  await formRef.value?.validate();
  const payload = normalizePayload();
  if (dialog.id) {
    await currentConfig.value.update(dialog.id, payload);
    ElMessage.success("更新成功");
  } else {
    if (activeTab.value === "ratings") {
      ElMessage.warning("评分记录请通过站点互动产生后再在后台维护。");
      return;
    }
    await currentConfig.value.create(payload);
    ElMessage.success("创建成功");
  }
  resetDialog();
  await loadReferenceData();
  await loadList();
}

async function removeRow(row: Record<string, any>) {
  await ElMessageBox.confirm(`确认删除${currentConfig.value.label}“${row.title || row.name || row.key || row.slug || row.id}”吗？`, "提示", {
    type: "warning",
  });
  await currentConfig.value.remove(row.id);
  ElMessage.success("删除成功");
  await loadReferenceData();
  await loadList();
}

async function moderateComment(row: Record<string, any>, action: "approve" | "reject") {
  await (action === "approve" ? CmsAPI.approveComment(row.id) : CmsAPI.rejectComment(row.id));
  ElMessage.success(action === "approve" ? "评论已通过审核" : "评论已驳回");
  await loadList();
}

async function handlePublish(row: Record<string, any>, action: "publish" | "unpublish") {
  if (activeTab.value === "pages") {
    await (action === "publish" ? CmsAPI.publishPage(row.id) : CmsAPI.unpublishPage(row.id));
  }
  if (activeTab.value === "blog-posts") {
    await (action === "publish" ? CmsAPI.publishBlogPost(row.id) : CmsAPI.unpublishBlogPost(row.id));
  }
  ElMessage.success(action === "publish" ? "发布成功" : "下线成功");
  await loadList();
}

async function previewTemplate(row: Record<string, any>) {
  templatePreview.data = await CmsAPI.renderTemplate(row.id);
  templatePreview.visible = true;
}

async function previewDataset(row: Record<string, any>) {
  datasetPreview.data = await CmsAPI.previewDataset(row.id);
  datasetPreview.visible = true;
}

function resolveSiteRoute(row: Record<string, any>) {
  if (activeTab.value === "blog-posts") {
    return `/site/blog/${row.slug}`;
  }
  return `/site/${row.slug}`;
}

function openSiteRoute(row: Record<string, any>) {
  window.open(resolveSiteRoute(row), "_blank", "noopener");
}

function resolveRowActions(row: Record<string, any>): RowAction[] {
  const actions: RowAction[] = [];
  if (activeTab.value === "pages" || activeTab.value === "blog-posts") {
    actions.push({
      key: row.status === 1 ? "unpublish" : "publish",
      label: row.status === 1 ? "下线" : "发布",
      type: "success",
      handler: () => handlePublish(row, row.status === 1 ? "unpublish" : "publish"),
    });
    if (row.status === 1 && row.slug) {
      actions.push({
        key: "open-site",
        label: "站点",
        type: "info",
        handler: () => openSiteRoute(row),
      });
    }
  }
  if (activeTab.value === "templates") {
    actions.push({
      key: "preview-template",
      label: "预览",
      type: "warning",
      handler: () => previewTemplate(row),
    });
  }
  if (activeTab.value === "datasets") {
    actions.push({
      key: "preview-dataset",
      label: "预览",
      type: "warning",
      handler: () => previewDataset(row),
    });
  }
  if (activeTab.value === "comments") {
    actions.push({
      key: row.isApproved ? "reject" : "approve",
      label: row.isApproved ? "驳回" : "通过",
      type: row.isApproved ? "warning" : "success",
      handler: () => moderateComment(row, row.isApproved ? "reject" : "approve"),
    });
  }
  actions.push(
    {
      key: "edit",
      label: "编辑",
      type: "primary",
      handler: () => openDialog(row),
    },
    {
      key: "delete",
      label: "删除",
      type: "danger",
      handler: () => removeRow(row),
    },
  );
  return actions;
}

async function handleReset() {
  query.keyword = "";
  query.skipCount = 1;
  await loadList();
}

applyFormData(buildDefaultForm());
loadReferenceData().then(loadList);
</script>

<style scoped>
.cms-alert {
  margin-bottom: 16px;
}

.cms-preview-meta {
  margin-bottom: 16px;
}

.cms-preview-panel {
  margin-bottom: 16px;
  border: 1px solid var(--el-border-color);
  border-radius: 10px;
  overflow: hidden;
}

.cms-preview-panel__title {
  padding: 10px 14px;
  background: var(--el-fill-color-light);
  font-weight: 600;
}

.cms-preview-panel__body {
  min-height: 160px;
  padding: 16px;
  background: var(--el-bg-color);
}
</style>
