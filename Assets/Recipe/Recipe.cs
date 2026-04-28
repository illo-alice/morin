using System;
using System.Collections.Generic;

public class Recipe
{
    public List<IngredientDefinition> items = new();
    
    public struct Key : IEquatable<Key>
    {
        public MobType mobType;
        public SpiritType spiritType;
        public MobLevel mobLevel;

        public Key(MobType mobType, SpiritType spiritType, MobLevel mobLevel)
        {
            this.mobType = mobType;
            this.spiritType = spiritType;
            this.mobLevel = mobLevel;
        }

        public bool Equals(Key other)
        {
            return mobType == other.mobType && spiritType == other.spiritType && mobLevel == other.mobLevel;
        }

        public override bool Equals(object obj)
        {
            return obj is Key other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine((int)mobType, (int)spiritType, (int)mobLevel);
        }
    }
}
