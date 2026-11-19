using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    public static class SceneArtwork
    {
        public static string KeyFor(string location)
        {
            return location switch
            {
                "떡집" or "떡방앗간 · 다음 날" or "떡방앗간 · 저녁" => "RiceCakeShop",
                "공원" => "Park",
                "로비" or "영화관 로비" => "CinemaLobby",
                "천문대" => "Observatory",
                "걷는 골목" or "귀갓길" => "Street0",
                "방앗간 앞" => "Street1",
                "상영관" => "Street2",
                "호프집" => "Street3",
                "노래방" => "Culture0",
                "화방 앞" => "Culture1",
                "화방" => "Culture2",
                "독립서점" or "서점 열람석" => "Culture3",
                "대학교" => "Campus0",
                "대학교 잔디밭" => "Campus1",
                "동네 언덕" => "Campus2",
                "동네 언덕 · 그다음 날" => "Campus3",
                _ => null
            };
        }

        public static RawImage Add(RectTransform parent, string name, string key, bool cover = true)
        {
            if (string.IsNullOrEmpty(key)) return null;
            var last = key[key.Length - 1];
            var tile = last >= '0' && last <= '3' ? last - '0' : -1;
            var file = tile < 0 ? key : key.Substring(0, key.Length - 1);
            var texture = Resources.Load<Texture2D>("Story/Art/Backgrounds/" + file);
            if (texture == null) return null;

            var rect = UiFactory.Rect(name, parent);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            if (tile >= 0)
            {
                // Keep bilinear filtering away from the adjacent atlas tiles.
                var insetX = 2f / texture.width;
                var insetY = 2f / texture.height;
                image.uvRect = new Rect(tile % 2 * .5f + insetX, (tile < 2 ? .5f : 0f) + insetY,
                    .5f - 2f * insetX, .5f - 2f * insetY);
            }
            var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = cover ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = texture.width * image.uvRect.width / (texture.height * image.uvRect.height);
            return image;
        }
    }
}
