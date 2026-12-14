#if UNITY_EDITOR
using System;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Tests.WP1
{
    // Unity EditMode'da çalışan üretim seriştiricisinin test karşılığı.
    // Saf mantık testleri dotnet ile koşulurken bu dosya derlemeye
    // alınmaz; onun yerine aynı ISaveJsonSerializer arayüzünü taşıyan
    // bir test ortamı bağdaştırıcısı kullanılır.
    public class JsonUtilityTestSerializer : ISaveJsonSerializer
    {
        public string Serialize(SaveEnvelope envelope)
        {
            return JsonUtility.ToJson(envelope, true);
        }

        public bool TryDeserialize(string json, out SaveEnvelope envelope, out string error)
        {
            envelope = null;
            error = null;
            try
            {
                envelope = JsonUtility.FromJson<SaveEnvelope>(json);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            if (envelope == null)
            {
                error = "Save data could not be parsed.";
                return false;
            }

            return true;
        }
    }
}
#endif
