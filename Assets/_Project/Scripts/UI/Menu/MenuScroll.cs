using UnityEngine;
using UnityEngine.UI;

namespace BlobSurvivor.UI
{
    // Menü listelerinin kaydırması: uGUI'nin esnemesi uçta neredeyse görünen alan boyu kadar uzar; burada görünen
    // yüksekliğin en fazla %20'si kadar esner (telefonlardaki alışılmış his). Sadece dikey.
    public class MenuScroll : ScrollRect
    {
        private const float MaxOverscroll = 0.2f;

        protected override void SetContentAnchoredPosition(Vector2 position)
        {
            if (content != null && viewport != null)
            {
                float view = viewport.rect.height;
                float max = Mathf.Max(0f, content.rect.height - view); // içerik üstten çapalı: 0 = en üst
                float limit = view * MaxOverscroll;
                float y = position.y;
                if (y < 0f) y = -Soft(-y, limit);
                else if (y > max) y = max + Soft(y - max, limit);
                position.y = y;
            }
            base.SetContentAnchoredPosition(position);
        }

        // Taşma arttıkça limite yumuşakça yaklaşır (sert duvar hissi olmasın).
        private static float Soft(float over, float limit) => limit * (1f - 1f / (over / limit + 1f));
    }
}
