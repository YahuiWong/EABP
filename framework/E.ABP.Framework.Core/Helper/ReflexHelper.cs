using System;

namespace E.ABP.Framework.Core.Helper
{
    public static class ReflexHelper
    {

        #region 对象相关 
        /// <summary>
        /// 取对象属性值
        /// </summary>
        /// <param name="FieldName"></param>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static string? GetModelValue(string FieldName, object obj)
        {
            var targetType = obj.GetType();
            var property = targetType.GetProperty(FieldName);
            if (property == null)
            {
                return null;
            }

            var propertyValue = property.GetValue(obj, null);
            if (propertyValue == null)
            {
                return null;
            }

            var text = Convert.ToString(propertyValue);
            return string.IsNullOrEmpty(text) ? null : text;
        }


        /// <summary>
        /// 设置对象属性值
        /// </summary>
        /// <param name="FieldName"></param>
        /// <param name="Value"></param>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static bool SetModelValue(string FieldName, object Value, object obj)
        {
            var targetType = obj.GetType();
            var property = targetType.GetProperty(FieldName);
            if (property == null)
            {
                return false;
            }

            property.SetValue(obj, Value, null);
            return true;
        }
        #endregion
    }
}
