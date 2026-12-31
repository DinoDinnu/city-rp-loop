using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileRP.NPC
{
    /// <summary>
    /// Core data model for an NPC citizen.
    /// Contains identity, needs, schedule, memory, and relationship to player.
    /// Designed to be lightweight for pooling (max 30 active).
    /// </summary>
    [Serializable]
    public sealed class NPCData
    {
        // Identity
        public string npcId;
        public string fullName;
        public int age;
        public JobType job;
        public Vector3 homePosition;
        public Vector3 workplacePosition;
        public Personality personality;

        // Dynamic state
        public Needs needs = new Needs();
        public Mood mood = Mood.Neutral;
        public ScheduleEntry[] dailySchedule = Array.Empty<ScheduleEntry>();
        public List<MemoryEntry> memories = new List<MemoryEntry>();
        public float relationshipToPlayer; // -100 to +100

        // Runtime
        public bool isActiveSimulation; // true = full AI near player, false = cheap schedule sim
        public int currentScheduleIndex;

        public NPCData() { npcId = Guid.NewGuid().ToString(); }
    }

    [Serializable]
    public enum JobType
    {
        Unemployed,
        TaxiDriver,
        Mechanic,
        DeliveryWorker,
        Shopkeeper,
        Paramedic,
        PoliceOfficer,
        StreetVendor,
        OfficeWorker,
        FactoryWorker
    }

    [Serializable]
    public struct Personality
    {
        public float openness;      // 0-1
        public float conscientiousness;
        public float extraversion;
        public float agreeableness;
        public float neuroticism;
        public float honesty;
        public float bravery;
        public float curiosity;

        public static Personality Random() => new Personality
        {
            openness = UnityEngine.Random.value,
            conscientiousness = UnityEngine.Random.value,
            extraversion = UnityEngine.Random.value,
            agreeableness = UnityEngine.Random.value,
            neuroticism = UnityEngine.Random.value,
            honesty = UnityEngine.Random.value,
            bravery = UnityEngine.Random.value,
            curiosity = UnityEngine.Random.value
        };
    }

    [Serializable]
    public struct Needs
    {
        public float hunger;     // 0-100
        public float energy;     // 0-100
        public float money;      // 0-10000
        public float social;     // 0-100
        public float hygiene;    // 0-100

        public float GetMostUrgent() => Mathf.Min(hunger, energy, social, hygiene);
    }

    [Serializable]
    public enum Mood { Happy, Neutral, Annoyed, Angry, Scared, Sad, Excited }

    [Serializable]
    public struct ScheduleEntry
    {
        public float startHour;   // 0-24
        public float endHour;
        public Vector3 targetPosition;
        public string activity;   // "work", "home", "eat", "shop", "social"
        public bool isFlexible;
    }

    /// <summary>A single memory entry: what happened, where, when, and how strong.</summary>
    [System.Serializable]
    public struct MemoryEntry
    {
        public string eventType;      // e.g., "player_helped", "player_hit", "gossip_player_helped"
        public float impact;          // positive or negative
        public Vector3 location;      // where it happened
        public string detail;         // free text for UI/debug
        public float timestampHours;  // in-game hour when recorded
        public string sourceNpcId;    // who witnessed/originated it
    }

    /// <summary>Factory for creating varied NPC data.</summary>
    public static class NPCDataFactory
    {
        private static readonly string[] FirstNames = { "Raj", "Priya", "Arjun", "Anjali", "Vikram", "Kavya", "Rohan", "Meera", "Karan", "Neha" };
        private static readonly string[] LastNames = { "Sharma", "Patel", "Singh", "Gupta", "Reddy", "Kumar", "Das", "Rao", "Joshi", "Mehta" };

        public static NPCData CreateRandom(Vector3 homePos, Vector3 workPos, JobType job)
        {
            var data = new NPCData
            {
                fullName = $"{FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)]} {LastNames[UnityEngine.Random.Range(0, LastNames.Length)]}",
                age = UnityEngine.Random.Range(18, 70),
                job = job,
                homePosition = homePos,
                workplacePosition = workPos,
                personality = Personality.Random(),
                needs = new Needs { hunger = UnityEngine.Random.Range(30f, 80f), energy = UnityEngine.Random.Range(40f, 90f), money = UnityEngine.Random.Range(100f, 5000f), social = UnityEngine.Random.Range(20f, 80f), hygiene = UnityEngine.Random.Range(50f, 100f) },
                mood = Mood.Neutral,
                relationshipToPlayer = 0f,
                isActiveSimulation = false
            };
            data.dailySchedule = GenerateSchedule(data);
            return data;
        }

        private static ScheduleEntry[] GenerateSchedule(NPCData npc)
        {
            var list = new List<ScheduleEntry>();
            float workStart = npc.job == JobType.TaxiDriver ? 6f : 9f;
            float workEnd = workStart + 8f;
            list.Add(new ScheduleEntry { startHour = 0f, endHour = 7f, targetPosition = npc.homePosition, activity = "sleep", isFlexible = false });
            list.Add(new ScheduleEntry { startHour = 7f, endHour = workStart, targetPosition = npc.homePosition, activity = "eat", isFlexible = true });
            list.Add(new ScheduleEntry { startHour = workStart, endHour = workEnd, targetPosition = npc.workplacePosition, activity = "work", isFlexible = false });
            list.Add(new ScheduleEntry { startHour = workEnd, endHour = workEnd + 2f, targetPosition = npc.workplacePosition, activity = "shop", isFlexible = true });
            list.Add(new ScheduleEntry { startHour = workEnd + 2f, endHour = 22f, targetPosition = npc.homePosition, activity = "social", isFlexible = true });
            list.Add(new ScheduleEntry { startHour = 22f, endHour = 24f, targetPosition = npc.homePosition, activity = "sleep", isFlexible = false });
            return list.ToArray();
        }
    }
}