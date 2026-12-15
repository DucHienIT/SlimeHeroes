using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    /// <summary>Soft currency used to upgrade items. Implemented by the host game.</summary>
    public interface ICurrencyProvider
    {
        int Coins { get; }

        /// <summary>Spend <paramref name="amount"/> if affordable. Returns false (and spends nothing) otherwise.</summary>
        bool TrySpend(int amount);
    }

    /// <summary>Heroes that can wear equipment. Implemented by the host game.
    /// A game with a single character can return one hero id.</summary>
    public interface IEquipmentHeroProvider
    {
        IReadOnlyList<string> HeroIds { get; }

        string GetHeroName(string heroId);

        /// <summary>Hero HP before equipment (base + any other game bonus such as talents).
        /// Equipment percentage bonuses are applied on top of this plus equipment flat HP.</summary>
        int GetBaseHP(string heroId);

        /// <summary>Hero damage before equipment. See <see cref="GetBaseHP"/>.</summary>
        int GetBaseDamage(string heroId);

        /// <summary>False if the hero is still locked; <paramref name="lockMessage"/> is shown on the equipment screen.</summary>
        bool IsHeroUnlocked(string heroId, out string lockMessage);
    }

    /// <summary>Optional: shows the selected hero in the equipment screen (e.g. a 3D model rendered to a RawImage).</summary>
    public interface IEquipmentHeroPreview
    {
        void ShowHero(string heroId);
    }

    /// <summary>Loads the icon sprite of an item. Default: <see cref="EquipmentIconDatabase"/>.</summary>
    public interface IEquipmentIconProvider
    {
        void LoadIcon(string itemId, Action<Sprite> onLoaded);
    }

    /// <summary>Key/value persistence for equipment JSON. Default: <see cref="PlayerPrefsEquipmentStorage"/>.</summary>
    public interface IEquipmentStorage
    {
        string Load(string key);
        void Save(string key, string json);
    }

    public sealed class PlayerPrefsEquipmentStorage : IEquipmentStorage
    {
        public string Load(string key) => PlayerPrefs.GetString(key, string.Empty);

        public void Save(string key, string json)
        {
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
        }
    }
}
