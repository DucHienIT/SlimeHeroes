using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Imba.Equipment
{
    /// <summary>
    /// Drop-in initializer for projects that do not have their own hero/currency systems yet
    /// (heroes are listed in the inspector, coins are stored in PlayerPrefs).
    /// Projects with their own systems should instead call <see cref="EquipmentService.Initialize"/>
    /// from their own bootstrap with their own provider implementations (see ButtonClashEquipmentBridge for an example).
    /// Must run before any equipment UI is enabled (execution order -500).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class EquipmentBootstrap : MonoBehaviour, IEquipmentHeroProvider, ICurrencyProvider
    {
        [Serializable]
        public class HeroEntry
        {
            public string id = "0";
            public string name = "Hero";
            public int baseHP = 100;
            public int baseDamage = 10;
        }

        [SerializeField] private EquipmentDatabase database;
        [SerializeField] private List<HeroEntry> heroes = new List<HeroEntry> { new HeroEntry() };
        [SerializeField] private string coinsKey = "Equipment_Coins";
        [SerializeField] private int startingCoins = 1000;
        [SerializeField] private bool dontDestroyOnLoad = true;

        /// <summary>Raised when coins change, so the game can refresh its coin display.</summary>
        public event Action<int> CoinsChanged;

        private void Awake()
        {
            if (EquipmentService.Instance != null && dontDestroyOnLoad)
            {
                Destroy(gameObject);
                return;
            }
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
            if (!PlayerPrefs.HasKey(coinsKey)) PlayerPrefs.SetInt(coinsKey, startingCoins);
            EquipmentService.Initialize(database, this, this);
        }

        public IReadOnlyList<string> HeroIds => heroes.Select(h => h.id).ToList();
        public string GetHeroName(string heroId) => Find(heroId)?.name ?? heroId;
        public int GetBaseHP(string heroId) => Find(heroId)?.baseHP ?? 0;
        public int GetBaseDamage(string heroId) => Find(heroId)?.baseDamage ?? 0;

        public bool IsHeroUnlocked(string heroId, out string lockMessage)
        {
            lockMessage = string.Empty;
            return true;
        }

        public int Coins => PlayerPrefs.GetInt(coinsKey, 0);

        public bool TrySpend(int amount)
        {
            if (Coins < amount) return false;
            AddCoins(-amount);
            return true;
        }

        public void AddCoins(int amount)
        {
            PlayerPrefs.SetInt(coinsKey, Coins + amount);
            CoinsChanged?.Invoke(Coins);
        }

        private HeroEntry Find(string id) => heroes.FirstOrDefault(h => h.id == id);
    }
}
