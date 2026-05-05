using System;
using System.Collections.Generic;

public class Recipe
{
    public List<IngredientData> items = new();
    
    [Serializable]
    public struct Key : IEquatable<Key>
    {
        public BiomeType biomeType;
        public MobType mobType;
        public SpiritType spiritType;
        public MobLevel mobLevel;

        public Key(BiomeType biomeType, MobType mobType, SpiritType spiritType, MobLevel mobLevel)
        {
            this.biomeType = biomeType;
            this.mobType = mobType;
            this.spiritType = spiritType;
            this.mobLevel = mobLevel;
        }

        public bool Equals(Key other)
        {
            return biomeType == other.biomeType &&
                   mobType == other.mobType &&
                   spiritType == other.spiritType &&
                   mobLevel == other.mobLevel;
        }

        public override bool Equals(object obj)
        {
            return obj is Key other && Equals(other);
        }

        public override int GetHashCode()
        {
            return RandomUtil.Hash((int)biomeType, (int)mobType, (int)spiritType, (int)mobLevel);
        }

        public int GetDeterministicHash()
        {
            return RandomUtil.Hash((int)biomeType, (int)mobType, (int)spiritType, (int)mobLevel);
        }
    }
}
