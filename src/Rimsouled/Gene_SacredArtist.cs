using EMF;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rimsouled
{
    public class Gene_SacredArtist : Gene_BasicResource
    {
        protected SoulCore MainCore;
        //optional
        protected SoulCore SecondaryCore = null;


        protected SoulCore _ActiveCore = null;
        public SoulCore ActiveCore => _ActiveCore;

        public bool HasSecondaryCore => SecondaryCore != null;
        public bool CanHaveSecondaryCore => MainCore != null && MainCore.CoreType == RimsouledDefOf.Rimsouled_PureMadra;


        public override void PostAdd()
        {
            base.PostAdd();

            if (MainCore == null)
            {
                AddCoreOfType(RimsouledDefOf.Rimsouled_PureMadra, false);
            }
        }


        public void SetActiveCore(SoulCore Core)
        {
            _ActiveCore = Core;
        }


        public IEnumerable<SoulCore> GetCores()
        {
            yield return MainCore;

            if (SecondaryCore != null)
            {
                yield return SecondaryCore;
            }
        }


        public SoulCore GetCoreOfType(AbilityResourceDef resourceDef)
        {
            return GetCores().Where(x => x.CoreType != null && x.CoreType == resourceDef).FirstOrDefault();
        }
        

        public void AddCoreOfType(AbilityResourceDef resourceDef, bool IsSecondaryCore = false)
        {
            if (!IsSecondaryCore)
            {
                if (MainCore != null)
                {

                }

                MainCore = new SoulCore(resourceDef);

                if (ActiveCore == null)
                {
                    SetActiveCore(MainCore);
                }
            }
            else
            {
                if (SecondaryCore != null)
                {

                }

                SecondaryCore = new SoulCore(resourceDef);

                if (ActiveCore == null)
                {
                    SetActiveCore(SecondaryCore);
                }
            }


 
        }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Deep.Look(ref MainCore, "mainCore");
            Scribe_Deep.Look(ref SecondaryCore, "secondaryCore");
        }
    }
}
