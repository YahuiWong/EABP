import { defineStore } from "pinia";

export const layoutStore = defineStore("layout",()=>{
  const isCollapse =ref(false);


  function changeisCollapse(){
    isCollapse.value=!isCollapse.value;
  }
  return {isCollapse,changeisCollapse};
});
