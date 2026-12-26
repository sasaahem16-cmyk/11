using System.Collections.Generic;
using UnityEngine;

namespace MarkStone
{
    public enum SquadRole { Assault, Flank, Hold }

    // Once a second, hands alerted guards different jobs so they do not all rush together.
    public sealed class SquadDirector : MonoBehaviour
    {
        public CampaignGame Game;
        float timer;
        readonly List<PatrolGuard> alerted=new List<PatrolGuard>();
        void Update()
        {
            if(!Game||!Game.IsPlaying||!Game.Player||(timer-=Time.deltaTime)>0)return;
            timer=1f;alerted.Clear();
            foreach(var g in PatrolGuard.Active)if(g.Alive&&g.Alerted)alerted.Add(g);
            var player=Game.Player.transform.position;
            alerted.Sort((a,b)=>(a.transform.position-player).sqrMagnitude.CompareTo((b.transform.position-player).sqrMagnitude));
            for(int i=0;i<alerted.Count;i++)alerted[i].Role=i<2?SquadRole.Assault:i<4?SquadRole.Flank:SquadRole.Hold;
        }
    }
}
