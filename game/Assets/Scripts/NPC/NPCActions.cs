using UnityEngine;

namespace MobileRP.NPC
{
    /// <summary>
    /// Lightweight action set invoked by UtilityAI. Each action updates the NPC's
    /// needs/mood and logs intent; movement/animation hooks can be layered on later
    /// without changing the UtilityAI call sites.
    /// </summary>
    public sealed class NPCActions
    {
        private readonly NPCData _data;

        public NPCActions(NPCData data)
        {
            _data = data;
        }

        public void Walk()
        {
            _data.needs.social = Mathf.Min(100f, _data.needs.social + 2f);
            _data.needs.energy = Mathf.Max(0f, _data.needs.energy - 0.5f);
        }

        public void Sit()
        {
            _data.needs.energy = Mathf.Min(100f, _data.needs.energy + 5f);
        }

        public void Work()
        {
            _data.needs.money += 25f;
            _data.needs.energy = Mathf.Max(0f, _data.needs.energy - 2f);
        }

        public void Shop()
        {
            _data.needs.hunger = Mathf.Min(100f, _data.needs.hunger + 10f);
            _data.needs.money = Mathf.Max(0f, _data.needs.money - 10f);
        }

        public void Talk()
        {
            _data.needs.social = Mathf.Min(100f, _data.needs.social + 10f);
        }

        public void Eat()
        {
            _data.needs.hunger = Mathf.Min(100f, _data.needs.hunger + 40f);
            _data.needs.money = Mathf.Max(0f, _data.needs.money - 5f);
        }

        public void Drive()
        {
            _data.needs.money += 15f;
            _data.needs.energy = Mathf.Max(0f, _data.needs.energy - 1f);
        }

        public void Flee()
        {
            _data.mood = Mood.Scared;
            _data.needs.energy = Mathf.Max(0f, _data.needs.energy - 3f);
        }

        public void CallPolice()
        {
            _data.mood = Mood.Neutral;
        }

        public void Fight()
        {
            _data.mood = Mood.Angry;
            _data.needs.energy = Mathf.Max(0f, _data.needs.energy - 6f);
        }

        public void Complain()
        {
            _data.needs.social = Mathf.Min(100f, _data.needs.social + 2f);
        }

        public void Laugh()
        {
            _data.mood = Mood.Happy;
            _data.needs.social = Mathf.Min(100f, _data.needs.social + 3f);
        }

        public void Gossip()
        {
            _data.needs.social = Mathf.Min(100f, _data.needs.social + 6f);
        }
    }
}
