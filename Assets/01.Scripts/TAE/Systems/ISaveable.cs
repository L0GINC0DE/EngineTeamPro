namespace _01.Scripts.TAE.Systems
{
    public interface ISaveable
    {
        string name { get; }

        void Save(SaveData data);
        void Load(SaveData data);
    }
}
