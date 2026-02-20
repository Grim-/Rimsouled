using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Rimsouled
{
    //when a thing dies with this, it might spawn a remenant
    public class Hediff_Spiritual : HediffWithComps
    {
        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
        {
            base.Notify_PawnDied(dinfo, culprit);
        }
    }
}
