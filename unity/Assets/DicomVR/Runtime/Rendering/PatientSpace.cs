using DicomVR.Core.Domain.Geometry;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using UnityEngine;

namespace DicomVR.Unity.Rendering
{
    /// <summary>
    /// Converts patient millimetres (DICOM LPS, right-handed) to the space of the model in the scene
    /// (left-handed, Y up, 1 unit = 100 mm, centred in the volume). Swapping Y and Z changes the handedness.
    /// </summary>
    public sealed class PatientSpace
    {
        public const double UnitsPerMm = 0.01;

        private readonly Vector3d _centre;

        public PatientSpace(VolumeGeometry geometry)
        {
            _centre = geometry.VoxelToPatient(new VoxelCoordinate(
                (geometry.Rows - 1) / 2.0, (geometry.Columns - 1) / 2.0, (geometry.Slices - 1) / 2.0));
        }

        public static Vector3 Direction(Vector3d d) => new Vector3((float)d.X, (float)d.Z, (float)d.Y);

        public Vector3 ToModel(Vector3d mm) => Direction((mm - _centre) * UnitsPerMm);

        public Vector3d ToPatient(Vector3 model) =>
            new Vector3d(model.x, model.z, model.y) * (1 / UnitsPerMm) + _centre;

        public Ray3d ToPatient(Ray modelRay) =>
            new Ray3d(
                ToPatient(modelRay.origin),
                new Vector3d(modelRay.direction.x, modelRay.direction.z, modelRay.direction.y));
    }
}
