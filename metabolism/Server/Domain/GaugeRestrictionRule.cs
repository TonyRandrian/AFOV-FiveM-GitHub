using metabolism.Shared;

namespace metabolism.Server.Domain
{
    public class GaugeRestrictionRule
    {
        public string GaugeName { get; set; }
        public InjuryState State { get; set; }
        public ActionRestriction Restrictions { get; set; } = ActionRestriction.NONE;
    }
}
