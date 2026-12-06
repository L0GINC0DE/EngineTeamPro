using System.Collections;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    public abstract class PatternBase : ScriptableObject
    {
        public abstract IEnumerator Execute(PatternRunner runner);
    }
}
