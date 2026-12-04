using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Domain.Imaging
{
    /// <summary>
    /// Linear modality LUT of CT: HU = stored · RescaleSlope + RescaleIntercept (topic 3.1).
    /// </summary>
    public readonly struct RescaleFunction
    {
        public readonly double Slope;
        public readonly double Intercept;

        public RescaleFunction(double slope, double intercept)
        {
            Slope = slope;
            Intercept = intercept;
        }

        public static RescaleFunction Identity => new RescaleFunction(1, 0);

        public short ToHounsfield(int storedValue)
        {
            var hu = System.Math.Round(storedValue * Slope + Intercept);
            if (hu < HounsfieldVolume.MinHounsfield)
            {
                return HounsfieldVolume.MinHounsfield;
            }

            if (hu > HounsfieldVolume.MaxHounsfield)
            {
                return HounsfieldVolume.MaxHounsfield;
            }

            return (short)hu;
        }
    }
}
