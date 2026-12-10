using System;
using System.IO;
using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public sealed class AlignmentSettingsStore : MonoBehaviour
    {
        const string FileName = "spatial_synergy_alignment_settings.json";

        [Serializable]
        public sealed class AlignmentSaveData
        {
            public int version = 2;
            public ModelAlignmentSettings model1 = new ModelAlignmentSettings();
            public ModelAlignmentSettings model2 = new ModelAlignmentSettings();
        }

        public string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public void Save(ModelLayer model1Layer, ModelLayer model2Layer)
        {
            var data = new AlignmentSaveData();

            if (model1Layer != null)
                data.model1 = model1Layer.Alignment;

            if (model2Layer != null)
                data.model2 = model2Layer.Alignment;

            var json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
        }

        public bool TryLoad(out AlignmentSaveData data)
        {
            data = null;

            if (!File.Exists(SavePath))
                return false;

            var json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<AlignmentSaveData>(json);

            data?.model1?.Clamp();
            data?.model2?.Clamp();

            return data != null;
        }
    }
}
