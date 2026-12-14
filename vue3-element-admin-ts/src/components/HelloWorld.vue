<script setup lang="ts">
import variables from "@/styles/variables.module.scss";
console.log(variables.bgColor)
console.log(import.meta.env.VITE_APP_PORT)
defineProps<{
  msg: string
}>()
</script>

<template>
  <div class="greetings">
    <h1 class="green">{{ msg }}</h1>
    <h3>
      You’ve successfully created a project with
      <a href="https://vite.dev/" target="_blank" rel="noopener">Vite</a> +
      <a href="https://vuejs.org/" target="_blank" rel="noopener">Vue 3</a>. What's next?
    </h3>
    <div>
      <el-button type="success"><i-ep-SuccessFilled />Success</el-button>
      <el-button type="info"><i-ep-InfoFilled />Info</el-button>
      <el-button type="warning"><i-ep-WarningFilled />Warning</el-button>
      <el-button type="danger"><i-ep-WarnTriangleFilled />Danger</el-button>
    </div>
    <div>
      <h3>SVG 本地图标</h3>
      <el-button type="info"><svg-icon icon-class="block" />SVG 本地图标</el-button>
    </div>
    <div class="box" >
      <span>
        .box
      </span>
    </div>
    <div style="width:100px;height:100px" :style="{ 'background-color': variables.bgColor }" >
      <span>
        SCSS 全局变量
      </span>
    </div>
    <div class="box"></div>

  </div>

</template>

<style lang="scss" scoped>
h1 {
  font-weight: 500;
  font-size: 2.6rem;
  position: relative;
  top: -10px;
}

h3 {
  font-size: 1.2rem;
}

.greetings h1,
.greetings h3 {
  text-align: center;
}
.box{
  width: 100px;
  height: 100px;
  background-color: $bg-color;
}
@media (min-width: 1024px) {

  .greetings h1,
  .greetings h3 {
    text-align: left;
  }
}
</style>
