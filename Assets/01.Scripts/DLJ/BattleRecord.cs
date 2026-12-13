using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 스테이지별 전투 기록(승리/패배 횟수, 최고 잔여 체력)을 JSON 파일로 저장하고 불러옴.
// StageFlow가 생성해서 전투 결과가 나올 때마다 호출함. (씬 배치 필요 없음)
public sealed class BattleRecord
{
    [Serializable]
    public sealed class StageEntry
    {
        public string stageName;
        public int wins;
        public int defeats;
        public int bestRemainingHP;
    }

    [Serializable]
    private sealed class RecordFile
    {
        public List<StageEntry> stages = new();
    }

    private const string FileName = "battle_record.json";

    private readonly string path;
    private RecordFile data = new();

    public IReadOnlyList<StageEntry> Stages => data.stages;

    public BattleRecord()
    {
        path = Path.Combine(Application.persistentDataPath, FileName);
        Load();
    }

    public void RecordWin(StageSO stage, int remainingHP)
    {
        StageEntry entry = GetOrCreate(stage);
        entry.wins++;
        entry.bestRemainingHP = Mathf.Max(entry.bestRemainingHP, remainingHP);
        Save();
    }

    public void RecordDefeat(StageSO stage)
    {
        GetOrCreate(stage).defeats++;
        Save();
    }

    private StageEntry GetOrCreate(StageSO stage)
    {
        string stageName = stage != null ? stage.name : "Unknown";
        StageEntry entry = data.stages.Find(e => e.stageName == stageName);
        if (entry != null) return entry;

        entry = new StageEntry { stageName = stageName };
        data.stages.Add(entry);
        return entry;
    }

    private void Load()
    {
        if (!File.Exists(path)) return;

        try
        {
            string json = File.ReadAllText(path);
            data = JsonUtility.FromJson<RecordFile>(json) ?? new RecordFile();
            data.stages ??= new List<StageEntry>();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"[BattleRecord] 기록 파일을 읽지 못함: {e.Message}");
            data = new RecordFile();
        }
        catch (ArgumentException e)
        {
            // JSON 형식이 깨진 경우. 손상된 파일은 무시하고 새 기록으로 시작.
            Debug.LogWarning($"[BattleRecord] 기록 파일이 손상됨, 새로 시작: {e.Message}");
            data = new RecordFile();
        }
    }

    private void Save()
    {
        try
        {
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"[BattleRecord] 기록 파일을 저장하지 못함: {e.Message}");
        }
    }
}
