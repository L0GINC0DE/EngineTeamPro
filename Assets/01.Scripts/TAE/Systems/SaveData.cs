using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace _01.Scripts.TAE.Systems
{
    [Serializable]
    public class SaveData
    {
        [JsonProperty]
        private readonly Dictionary<string, JToken> dataMap = new();

        public void Set<T>(string key, T value)
        {
            dataMap[key] = value is null ? JValue.CreateNull() : JToken.FromObject(value);
        }

        public T Get<T>(string key, T defaultValue = default)
        {
            return dataMap.TryGetValue(key, out JToken value) ? value.ToObject<T>() : defaultValue;
        }

        public bool Has(string key) => dataMap.ContainsKey(key);
    }
}
