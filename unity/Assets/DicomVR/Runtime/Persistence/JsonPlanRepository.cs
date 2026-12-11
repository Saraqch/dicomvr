using System.IO;
using DicomVR.Core.Application.Features.SurgicalPlan;
using DicomVR.Core.Application.Ports;
using UnityEngine;

namespace DicomVR.Unity.Persistence
{
    /// <summary>Stores each surgical plan in one JSON file (HU-13).</summary>
    public sealed class JsonPlanRepository : IPlanRepository
    {
        public void Save(SurgicalPlanDocument plan, string path) =>
            File.WriteAllText(path, JsonUtility.ToJson(plan, true));

        public SurgicalPlanDocument Load(string path)
        {
            var plan = JsonUtility.FromJson<SurgicalPlanDocument>(File.ReadAllText(path));
            if (plan == null || plan.trayectorias == null || plan.trayectorias.Count == 0)
            {
                throw new InvalidDataException("El archivo no tiene un plan de DicomVR.");
            }

            return plan;
        }
    }
}
