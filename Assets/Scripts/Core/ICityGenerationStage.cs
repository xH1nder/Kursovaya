using System;

namespace CityGeneration.Core
{
    /// <summary>
    /// A deterministic generation step. The same Random instance is passed through the whole pipeline.
    /// </summary>
    public interface ICityGenerationStage
    {
        void Execute(CityData data, CityParameters parameters, Random random);
    }
}
