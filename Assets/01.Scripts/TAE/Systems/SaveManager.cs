using System.Collections.Generic;
using System.IO;
using _01.Scripts.TAE.CoreLib;
using Newtonsoft.Json;
using UnityEngine;

namespace _01.Scripts.TAE.Systems
{
    public class SaveManager : MonoSingleton<SaveManager>
    {
        private string saveFilePath;
        private readonly List<ISaveable> saves = new();

        public SaveData CurrentData { get; private set; } = new();
        public void ResetData() => CurrentData = new SaveData();

        protected override void Awake()
        {
            base.Awake();
            saveFilePath = Path.Combine(Application.persistentDataPath, "SaveGame.json");
        }

        public void Register(ISaveable saveable)
        {
            if (saveable != null && !saves.Contains(saveable))
                saves.Add(saveable);
        }

        public void Unregister(ISaveable saveable) => saves.Remove(saveable);

        public void Save()
        {
            try
            {
                saves.ForEach(saveable => saveable.Save(CurrentData));
                string json = JsonConvert.SerializeObject(CurrentData);
                File.WriteAllText(saveFilePath, json);
            }
            catch (IOException exception)
            {
                Debug.LogError($"저장 파일을 쓸 수 없습니다. {exception.Message}", this);
            }
            catch (JsonException exception)
            {
                Debug.LogError($"저장 데이터를 JSON으로 변환할 수 없습니다. {exception.Message}", this);
            }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(saveFilePath)) return;

                string json = File.ReadAllText(saveFilePath);
                CurrentData = JsonConvert.DeserializeObject<SaveData>(json) ?? new SaveData();
                saves.ForEach(saveable => saveable.Load(CurrentData));
            }
            catch (IOException exception)
            {
                Debug.LogError($"저장 파일을 읽을 수 없습니다. {exception.Message}", this);
            }
            catch (JsonException exception)
            {
                Debug.LogError($"저장 파일의 JSON을 읽을 수 없습니다. {exception.Message}", this);
            }
        }
    }
}
