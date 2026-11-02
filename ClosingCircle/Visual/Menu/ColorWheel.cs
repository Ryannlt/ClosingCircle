using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hue around the circumference, saturation with the radius, brightness on a slider beside it. A wheel rather
// than a triangle because the hit test is one conversion to polar, and a triangle's is not.
//
// The texture is generated the way GradientTexture already builds the wall's ramp, since the mod ships no
// images. Built once and shared: it never changes, only the marker moves.

namespace ClosingCircle.Visual.Menu
{
    public class ColorWheel : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private const int Resolution = 192;

        private static Texture2D _face;
        private static Sprite _sprite;

        private RectTransform _rect;
        private RectTransform _marker;
        private Image _markerFill;

        private float _hue;
        private float _saturation = 1f;
        private float _value = 1f;

        // Raised on drag only. A change that came from the channel sliders must not echo back out, or the two
        // controls chase each other.
        public Action<Color> Picked;

        public static Texture2D Face()
        {
            if (_face != null) return _face;

            _face = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
            {
                name = GameFont.Mine + "Wheel",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = Resolution * 0.5f;

            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    if (distance > 1f)
                    {
                        _face.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float hue = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg / 360f, 1f);
                    Color color = Hsv(hue, distance, 1f);

                    // Feathered at the rim so the circle has no staircase on it.
                    color.a = Mathf.Clamp01((1f - distance) * Resolution * 0.25f);
                    _face.SetPixel(x, y, color);
                }
            }

            _face.Apply();
            return _face;
        }

        // Cached alongside the texture: the panel rebuilds its categories on every push, and creating a sprite
        // per rebuild leaked one each time.
        public static Sprite Sprite()
        {
            if (_sprite != null) return _sprite;

            Texture2D face = Face();
            _sprite = UnityEngine.Sprite.Create(face, new Rect(0f, 0f, face.width, face.height),
                                                new Vector2(0.5f, 0.5f));
            return _sprite;
        }

        public void Bind(RectTransform rect, RectTransform marker, Image markerFill)
        {
            _rect = rect;
            _marker = marker;
            _markerFill = markerFill;
        }

        // Moves the marker to match a color that came from somewhere else, without raising Picked.
        public void Show(Color color)
        {
            Color.RGBToHSV(color, out _hue, out _saturation, out _value);
            Place(color);
        }

        public void SetValue(float value)
        {
            _value = Mathf.Clamp01(value);
            Emit();
        }

        public float Value => _value;

        // The controller's way in: the stick moves the marker across the wheel the way it points, through the
        // middle when that is the way there. A black pick has no color to steer, so it is lit first.
        public void Steer(Vector2 delta)
        {
            float angle = _hue * Mathf.PI * 2f;
            Vector2 point = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * _saturation + delta;
            if (point.sqrMagnitude > 1f) point.Normalize();

            _saturation = point.magnitude;
            if (_saturation > 0.0001f) _hue = Mathf.Repeat(Mathf.Atan2(point.x, point.y) / (Mathf.PI * 2f), 1f);
            if (_value < 0.05f) _value = 1f;

            Emit();
        }

        public void OnPointerDown(PointerEventData eventData) => Take(eventData);

        public void OnDrag(PointerEventData eventData) => Take(eventData);

        private void Take(PointerEventData eventData)
        {
            if (_rect == null) return;

            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _rect, eventData.position, eventData.pressEventCamera, out local)) return;

            float radius = _rect.rect.width * 0.5f;
            if (radius <= 0f) return;

            Vector2 offset = local / radius;
            float distance = Mathf.Min(offset.magnitude, 1f);

            _hue = Mathf.Repeat(Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg / 360f, 1f);
            _saturation = distance;

            // With the brightness slider gone, a pick made while the color is black would stay black.
            if (_value < 0.05f) _value = 1f;

            Emit();
        }

        private void Emit()
        {
            Color color = Hsv(_hue, _saturation, _value);
            Place(color);

            if (Picked != null) Picked(color);
        }

        // Color.HSVToRGB is stripped from the IL2CPP game, so this is the standard six-sector conversion.
        private static Color Hsv(float hue, float saturation, float value)
        {
            float h = Mathf.Repeat(hue, 1f) * 6f;
            int sector = Mathf.FloorToInt(h);
            float f = h - sector;
            float p = value * (1f - saturation);
            float q = value * (1f - saturation * f);
            float t = value * (1f - saturation * (1f - f));

            switch (sector)
            {
                case 0: return new Color(value, t, p);
                case 1: return new Color(q, value, p);
                case 2: return new Color(p, value, t);
                case 3: return new Color(p, q, value);
                case 4: return new Color(t, p, value);
                default: return new Color(value, p, q);
            }
        }

        private void Place(Color color)
        {
            if (_marker == null || _rect == null) return;

            float radius = _rect.rect.width * 0.5f;
            float angle = _hue * Mathf.PI * 2f;

            _marker.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (_saturation * radius);

            if (_markerFill != null) _markerFill.color = color;
        }
    }
}
