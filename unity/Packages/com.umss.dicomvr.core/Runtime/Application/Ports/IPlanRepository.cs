using DicomVR.Core.Application.Features.SurgicalPlan;

namespace DicomVR.Core.Application.Ports
{
    /// <summary>Driven port: where surgical plans are stored. Version 1.0 uses one JSON file per plan.</summary>
    public interface IPlanRepository
    {
        void Save(SurgicalPlanDocument plan, string path);

        SurgicalPlanDocument Load(string path);
    }
}
