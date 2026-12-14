<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item label="关键字" prop="menuName">
          <el-input
            v-model="queryParams.menuName"
            placeholder="菜单名称"
            clearable
            @keyup.enter="handleQuery"
          />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="handleQuery">搜索</el-button>
          <el-button icon="refresh" @click="handleResetQuery">重置</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <div class="mb-10px">
        <el-button
          type="success"
          icon="plus"
          @click="handleOpenDialog('00000000-0000-0000-0000-000000000000')"
        >
          新增
        </el-button>
      </div>

      <el-table
        v-loading="loading"
        :data="menuTableData"
        highlight-current-row
        row-key="id"
        :default-expand-all="shouldExpandAllRows"
        :tree-props="{
          children: 'children',
          hasChildren: 'hasChildren',
        }"
      >
        <el-table-column label="菜单名称" min-width="200">
          <template #default="scope">
            <template v-if="scope.row.menuIcon && scope.row.menuIcon.startsWith('el-icon')">
              <el-icon style="vertical-align: -0.15em">
                <component :is="scope.row.menuIcon.replace('el-icon-', '')" />
              </el-icon>
            </template>
            <template v-else-if="scope.row.menuIcon">
              <div :class="`i-svg:${scope.row.menuIcon}`" />
            </template>
            {{ scope.row.menuName }}
          </template>
        </el-table-column>

        <el-table-column label="类型" align="center" width="80">
          <template #default="scope">
            <el-tag v-if="scope.row.menuType === MenuTypeEnum.CATALOG" type="warning">目录</el-tag>
            <el-tag v-if="scope.row.menuType === MenuTypeEnum.MENU" type="success">菜单</el-tag>
            <el-tag v-if="scope.row.menuType === MenuTypeEnum.BUTTON" type="danger">按钮</el-tag>
            <el-tag v-if="scope.row.menuType === MenuTypeEnum.EXTLINK" type="info">外链</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="路由名称" align="left" width="150" prop="routerName" />
        <el-table-column label="路由路径" align="left" width="150" prop="routerPath" />
        <el-table-column label="组件路径" align="left" width="250" prop="component" />
        <el-table-column label="权限标识" align="center" width="200" prop="permissionCode" />
        <el-table-column label="状态" align="center" width="80">
          <template #default="scope">
            <el-tag v-if="scope.row.state" type="success">显示</el-tag>
            <el-tag v-else type="info">隐藏</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="排序" align="center" width="80" prop="orderNum" />
        <el-table-column fixed="right" align="center" label="操作" width="220">
          <template #default="scope">
            <el-button
              v-if="scope.row.menuType == MenuTypeEnum.CATALOG || scope.row.menuType == MenuTypeEnum.MENU"

              type="primary"
              link
              size="small"
              icon="plus"
              @click.stop="handleOpenDialog(scope.row.id)"
            >
              新增
            </el-button>

            <el-button
              type="primary"
              link
              size="small"
              icon="edit"
              @click.stop="handleOpenDialog(undefined, scope.row.id)"
            >
              编辑
            </el-button>
            <el-button
              type="danger"
              link
              size="small"
              icon="delete"
              @click.stop="handleDelete(scope.row.id)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-drawer
      v-model="dialog.visible"
      :title="dialog.title"
      :size="drawerSize"
      @closed="handleDrawerClosed"
    >
      <el-form ref="menuFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="父级菜单" prop="parentId">
          <el-tree-select
            v-model="formData.parentId"
            placeholder="选择上级菜单"
            :data="menuOptions"
            filterable
            check-strictly
            :render-after-expand="false"
          />
        </el-form-item>

        <el-form-item label="菜单名称" prop="menuName">
          <el-input v-model="formData.menuName" placeholder="请输入菜单名称" />
        </el-form-item>

        <el-form-item label="菜单类型" prop="menuType">
          <el-radio-group v-model="formData.menuType" @change="handleMenuTypeChange">
            <el-radio :value="MenuTypeEnum.CATALOG">目录</el-radio>
            <el-radio :value="MenuTypeEnum.MENU">菜单</el-radio>
            <el-radio :value="MenuTypeEnum.BUTTON">按钮</el-radio>
            <el-radio :value="MenuTypeEnum.EXTLINK">外链</el-radio>
          </el-radio-group>
        </el-form-item>

        <el-form-item v-if="formData.menuType == MenuTypeEnum.EXTLINK" label="外链地址" prop="routerPath">
          <el-input v-model="formData.routerPath" placeholder="请输入外链完整路径" />
        </el-form-item>

        <el-form-item v-if="formData.menuType == MenuTypeEnum.MENU" prop="routerName">
          <template #label>
            <div class="flex-y-center">
              路由名称
              <el-tooltip placement="bottom" effect="light">
                <template #content>
                  如果需要开启缓存，需保证页面 defineOptions 中的 name 与此处一致，建议使用驼峰。
                </template>
                <el-icon class="ml-1 cursor-pointer">
                  <QuestionFilled />
                </el-icon>
              </el-tooltip>
            </div>
          </template>
          <el-input v-model="formData.routerName" placeholder="User" />
        </el-form-item>

        <el-form-item
          v-if="formData.menuType == MenuTypeEnum.CATALOG || formData.menuType == MenuTypeEnum.MENU"
          prop="routerPath"
        >
          <template #label>
            <div class="flex-y-center">
              路由路径
              <el-tooltip placement="bottom" effect="light">
                <template #content>
                  定义应用中不同页面对应的 URL 路径，目录需以 / 开头，菜单项不用。例如：系统管理目录
                  /system，系统管理下的用户管理菜单 user。
                </template>
                <el-icon class="ml-1 cursor-pointer">
                  <QuestionFilled />
                </el-icon>
              </el-tooltip>
            </div>
          </template>
          <el-input
            v-if="formData.menuType == MenuTypeEnum.CATALOG"
            v-model="formData.routerPath"
            placeholder="system"
          />
          <el-input v-else v-model="formData.routerPath" placeholder="user" />
        </el-form-item>
        <el-form-item v-if="formData.menuType == MenuTypeEnum.CATALOG" prop="component">
          <template #label>
            <div class="flex-y-center">
              布局路径
              <el-tooltip placement="bottom" effect="light">
                <template #content>
                  组件页面完整路径，相对于 src/，如 Layout，缺省后缀 .vue
                </template>
                <el-icon class="ml-1 cursor-pointer">
                  <QuestionFilled />
                </el-icon>
              </el-tooltip>
            </div>
          </template>

          <el-input v-model="formData.component" placeholder="Layout" style="width: 95%">
          </el-input>
        </el-form-item>
        <el-form-item v-if="formData.menuType == MenuTypeEnum.MENU" prop="component">
          <template #label>
            <div class="flex-y-center">
              组件路径
              <el-tooltip placement="bottom" effect="light">
                <template #content>
                  组件页面完整路径，相对于 src/views/，如 system/user/index，缺省后缀 .vue
                </template>
                <el-icon class="ml-1 cursor-pointer">
                  <QuestionFilled />
                </el-icon>
              </el-tooltip>
            </div>
          </template>

          <el-input v-model="formData.component" placeholder="system/user/index" style="width: 95%">
            <template v-if="formData.menuType == MenuTypeEnum.MENU" #prepend>src/views/</template>
            <template v-if="formData.menuType == MenuTypeEnum.MENU" #append>.vue</template>
          </el-input>
        </el-form-item>

         <!-- <el-form-item label="路由参数" prop="query">
          <el-input v-model="formData.query" placeholder="{'name':'111'}" />
        </el-form-item> -->
        <el-form-item v-if="formData.menuType == MenuTypeEnum.MENU">
          <template #label>
            <div class="flex-y-center">
              路由参数
              <el-tooltip placement="bottom" effect="light">
                <template #content>
                  组件页面使用 `useRoute().query.参数名` 获取路由参数值。
                </template>
                <el-icon class="ml-1 cursor-pointer">
                  <QuestionFilled />
                </el-icon>
              </el-tooltip>
            </div>
          </template>

          <div v-if="!formData.params || formData.params.length === 0">
            <el-button type="success" plain @click="formData.params = [{ key: '', value: '' }]">
              添加路由参数
            </el-button>
          </div>

          <div v-else>
            <div v-for="(item, index) in formData.params" :key="index">
              <el-input v-model="item.key" placeholder="参数名" style="width: 100px" />

              <span class="mx-1">=</span>

              <el-input v-model="item.value" placeholder="参数值" style="width: 100px" />

              <el-icon
                v-if="formData.params.indexOf(item) === formData.params.length - 1"
                class="ml-2 cursor-pointer color-[var(--el-color-success)]"
                style="vertical-align: -0.15em"
                @click="formData.params.push({ key: '', value: '' })"
              >
                <CirclePlusFilled />
              </el-icon>
              <el-icon
                class="ml-2 cursor-pointer color-[var(--el-color-danger)]"
                style="vertical-align: -0.15em"
                @click="formData.params.splice(formData.params.indexOf(item), 1)"
              >
                <DeleteFilled />
              </el-icon>
            </div>
          </div>
        </el-form-item>
        <el-form-item v-if="formData.menuType !== MenuTypeEnum.BUTTON" prop="visible" label="显示状态">
          <el-radio-group v-model="formData.visible">
            <el-radio :value="true">显示</el-radio>
            <el-radio :value="false">隐藏</el-radio>
          </el-radio-group>
        </el-form-item>



        <el-form-item
          v-if="formData.menuType === MenuTypeEnum.CATALOG || formData.menuType === MenuTypeEnum.MENU"
        >
          <template #label>
            <div class="flex-y-center">
              始终显示
              <el-tooltip placement="bottom" effect="light">
                <template #content>
                  选择“是”，即使目录或菜单下只有一个子节点，也会显示父节点。
                  <br />
                  选择“否”，如果目录或菜单下只有一个子节点，则只显示该子节点，隐藏父节点。
                  <br />
                  如果是叶子节点，请选择“否”。
                </template>
                <el-icon class="ml-1 cursor-pointer">
                  <QuestionFilled />
                </el-icon>
              </el-tooltip>
            </div>
          </template>

          <el-radio-group v-model="formData.alwaysShow">
            <el-radio :value="true">是</el-radio>
            <el-radio :value="false">否</el-radio>
          </el-radio-group>
        </el-form-item>

        <el-form-item v-if="formData.menuType === MenuTypeEnum.MENU" label="缓存页面">
          <el-radio-group v-model="formData.keepAlive">
            <el-radio :value="true">开启</el-radio>
            <el-radio :value="false">关闭</el-radio>
          </el-radio-group>
        </el-form-item>

        <el-form-item label="排序" prop="orderNum">
          <el-input-number
            v-model="formData.orderNum"
            style="width: 100px"
            controls-position="right"
            :min="0"
          />
        </el-form-item>

        <!-- 权限标识 -->
        <el-form-item v-if="formData.menuType == MenuTypeEnum.BUTTON" label="权限标识" prop="permissionCode">
          <el-input v-model="formData.permissionCode" placeholder="sys:user:add" />
        </el-form-item>

        <el-form-item v-if="formData.menuType !== MenuTypeEnum.BUTTON" label="图标" prop="menuIcon">
          <!-- 图标选择器 -->
          <icon-select v-model="formData.menuIcon" />
        </el-form-item>

        <el-form-item v-if="formData.menuType == MenuTypeEnum.CATALOG" label="跳转路由">
          <el-input v-model="formData.redirect" placeholder="跳转路由" />
        </el-form-item>
        <el-form-item label="启用状态" prop="state">
          <el-radio-group v-model="formData.state">
            <el-radio :value="true">启用</el-radio>
            <el-radio :value="false">禁用</el-radio>
          </el-radio-group>
        </el-form-item>
      </el-form>
      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="handleSubmit">确 定</el-button>
          <el-button @click="handleCloseDialog">取 消</el-button>
        </div>
      </template>
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import { useAppStore } from "@/store/modules/app.store";
import { DeviceEnum } from "@/enums/settings/device.enum";

import MenuAPI, { type MenuQuery, type MenuForm, type MenuVO } from "@/api/system/menu.api";
import { MenuTypeEnum } from "@/enums/system/menu.enum";
import {
  createDefaultMenuForm,
  normalizeMenuType,
  ROOT_MENU_ID,
} from "@/types/api/system/menu";

defineOptions({
  name: "SysMenu",
  inheritAttrs: false,
});

const appStore = useAppStore();

const queryFormRef = ref();
const menuFormRef = ref();

const loading = ref(false);
const dialog = reactive({
  title: "新增菜单",
  visible: false,
});

const drawerSize = computed(() => (appStore.device === DeviceEnum.DESKTOP ? "600px" : "90%"));
// 查询参数
const queryParams = reactive<MenuQuery>({});
const shouldExpandAllRows = computed(() => Boolean(queryParams.menuName?.trim() || queryParams.keywords?.trim()));
// 菜单表格数据
const menuTableData = ref<MenuVO[]>([]);
// 顶级菜单下拉选项
const menuOptions = ref<OptionType[]>([]);
const initialMenuFormData = ref<MenuForm>(createDefaultMenuForm());
const formData = ref<MenuForm>(createDefaultMenuForm());
// 表单验证规则
const rules = reactive({
  parentId: [{ required: true, message: "请选择父级菜单", trigger: "blur" }],
  menuName: [{ required: true, message: "请输入菜单名称", trigger: "blur" }],
  menuType: [{ required: true, message: "请选择菜单类型", trigger: "blur" }],
  routerName: [{ required: true, message: "请输入路由名称", trigger: "blur" }],
  routerPath: [{ required: true, message: "请输入路由路径", trigger: "blur" }],
  component: [{ required: true, message: "请输入组件路径", trigger: "blur" }],
  visible: [{ required: true, message: "请选择显示状态", trigger: "change" }],
  state: [{ required: true, message: "请选择启用状态", trigger: "change" }],
});

// 查询菜单
function handleQuery() {
  loading.value = true;
  MenuAPI.getList(queryParams)
    .then((data) => {
      menuTableData.value = data;
    })
    .finally(() => {
      loading.value = false;
    });
}

// 重置查询
function handleResetQuery() {
  queryFormRef.value.resetFields();
  handleQuery();
}

function cloneMenuForm(data: MenuForm): MenuForm {
  return {
    ...data,
    params: data.params?.map((item) => ({ ...item })) ?? [],
  };
}

function parseMenuParams(query?: string): NonNullable<MenuForm["params"]> {
  if (!query) {
    return [];
  }

  try {
    const parsed = JSON.parse(query) as Record<string, string>;
    return Object.entries(parsed).map(([key, value]) => ({
      key,
      value: String(value),
    }));
  } catch (error) {
    console.error("解析路由参数失败", error);
    return [];
  }
}

async function ensureMenuOptionsLoaded() {
  const data = await MenuAPI.getOptions(true);
  menuOptions.value = [{ value: ROOT_MENU_ID, label: "顶级菜单", children: data }];
}

function resetForm() {
  initialMenuFormData.value = createDefaultMenuForm();
  formData.value = createDefaultMenuForm();
  menuFormRef.value?.resetFields();
  menuFormRef.value?.clearValidate();
}

/**
 * 打开表单弹窗
 *
 * @param parentId 父菜单ID
 * @param menuId 菜单ID
 */
async function handleOpenDialog(parentId?: string, menuId?: string) {
  await ensureMenuOptionsLoaded();
  resetForm();

  if (menuId) {
    dialog.title = "编辑菜单";
    const data = await MenuAPI.getFormData(menuId);
    const normalizedForm = cloneMenuForm({
      ...createDefaultMenuForm(),
      ...data,
      parentId: data.parentId ?? ROOT_MENU_ID,
      menuType: normalizeMenuType(data.menuType) ?? MenuTypeEnum.MENU,
      params: parseMenuParams(data.query),
    });

    initialMenuFormData.value = cloneMenuForm(normalizedForm);
    formData.value = normalizedForm;
  } else {
    dialog.title = "新增菜单";
    const normalizedForm = cloneMenuForm({
      ...createDefaultMenuForm(),
      parentId: parentId?.toString() || ROOT_MENU_ID,
    });

    initialMenuFormData.value = cloneMenuForm(normalizedForm);
    formData.value = normalizedForm;
  }

  dialog.visible = true;
}

// 菜单类型切换
function handleMenuTypeChange(menuType?: number) {
  const normalizedType = normalizeMenuType(menuType) ?? MenuTypeEnum.MENU;
  formData.value.menuType = normalizedType;

  if (normalizedType === initialMenuFormData.value.menuType) {
    formData.value = cloneMenuForm(initialMenuFormData.value);
    return;
  }

  if (normalizedType === MenuTypeEnum.CATALOG) {
    formData.value.routerName = undefined;
    formData.value.permissionCode = undefined;
    formData.value.component = "Layout";
    formData.value.keepAlive = false;
    formData.value.visible = true;
    return;
  }

  if (normalizedType === MenuTypeEnum.MENU) {
    formData.value.permissionCode = undefined;
    formData.value.routerName =
      initialMenuFormData.value.menuType === MenuTypeEnum.MENU
        ? initialMenuFormData.value.routerName
        : "";
    formData.value.component =
      initialMenuFormData.value.menuType === MenuTypeEnum.MENU
        ? initialMenuFormData.value.component
        : "";
    formData.value.keepAlive = true;
    formData.value.visible = true;
    return;
  }

  if (normalizedType === MenuTypeEnum.BUTTON) {
    formData.value.routerName = undefined;
    formData.value.routerPath = undefined;
    formData.value.component = undefined;
    formData.value.menuIcon = undefined;
    formData.value.keepAlive = false;
    return;
  }

  if (normalizedType === MenuTypeEnum.EXTLINK) {
    formData.value.routerName = undefined;
    formData.value.component = undefined;
    formData.value.permissionCode = undefined;
    formData.value.keepAlive = false;
  }
}

/**
 * 提交表单
 */
function handleSubmit() {
  menuFormRef.value.validate((isValid: boolean) => {
    if (isValid) {
      const menuId = formData.value.id;
      if (menuId) {
        //修改时父级菜单不能为当前菜单
        if (formData.value.parentId == menuId) {
          ElMessage.error("父级菜单不能为当前菜单");
          return;
        }
        MenuAPI.update(menuId, formData.value).then(() => {
          ElMessage.success("修改成功");
          handleCloseDialog();
          handleQuery();
        });
      } else {
        MenuAPI.create(formData.value).then(() => {
          ElMessage.success("新增成功");
          handleCloseDialog();
          handleQuery();
        });
      }
    }
  });
}

// 删除菜单
function handleDelete(menuId: string) {
  if (!menuId) {
    ElMessage.warning("请勾选删除项");
    return false;
  }

  ElMessageBox.confirm("确认删除已选中的数据项?", "警告", {
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    type: "warning",
  }).then(
    () => {
      loading.value = true;
      MenuAPI.deleteById(menuId)
        .then(() => {
          ElMessage.success("删除成功");
          handleQuery();
        })
        .finally(() => {
          loading.value = false;
        });
    },
    () => {
      ElMessage.info("已取消删除");
    }
  );
}

// 关闭弹窗
function handleCloseDialog() {
  dialog.visible = false;
}

function handleDrawerClosed() {
  resetForm();
}
// watch(()=>formData.value.query,(newvalue,oldvalue) => {

//     const text =newvalue;//'{"name":"John", "birth":"1986-12-14", "city":"New York"}';
//      formData.value.params = [];
//     const obj = JSON.parse(text, function (key, value) {
//       console.log("key", key, "value", value);

//       formData.value.params?.push({ key: key, value: value });
//       return value;
//     });
//     console.log("解析后的对象", obj);
//     console.log("路由参数变化", newvalue);


// });

watch(
  () => formData.value.params,
  () => {
    const query: Record<string, string> = {};
    formData.value.params?.forEach((item) => {
      if (item.key) {
        query[item.key] = item.value;
      }
    });
    formData.value.query = Object.keys(query).length > 0 ? JSON.stringify(query) : "";
  },
  { deep: true }
);
onMounted(() => {
  handleQuery();
});
</script>
