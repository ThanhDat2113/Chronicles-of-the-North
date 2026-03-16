using System;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerFormation", menuName = "RPG/PlayerFormation")]
public class PlayerFormationConfig : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public CharacterData data;
        public int level = 1;
        [Range(0, 8)]
        public int gridSlot = 0;
    }

    [Tooltip("Tối đa 5 nhân vật")]
    public Entry[] slots;
}