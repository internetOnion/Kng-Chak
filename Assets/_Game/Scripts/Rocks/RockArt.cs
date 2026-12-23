using KngChak.Combat;
using KngChak.Data;
using UnityEngine;

namespace KngChak.Rocks
{
    /// <summary>
    /// The extra art on a rock (#83): glowing cracks while it's primed, a tail on comets, and pieces that
    /// fly apart when it breaks. Rock picks the sprite; this finds the parts that belong to it.
    /// PrimeGlow colours <see cref="Cracks"/>.
    /// </summary>
    [RequireComponent(typeof(Rock), typeof(SpriteRenderer))]
    public class RockArt : MonoBehaviour
    {
        [Header("Break pieces")]
        [SerializeField, Min(0f)] private float _pieceSpeed = 7f;
        [SerializeField, Min(0f)] private float _pieceSpinDeg = 240f;
        [SerializeField, Min(0.01f)] private float _pieceSeconds = 0.8f; // until they have faded out

        // Shared by every rock, so the scene is searched once instead of once per rock
        private static PlanetHealth s_planet;

        private Rock _rock;
        private SpriteRenderer _body;
        private Sprite _dressedAs; // the body sprite the parts below belong to
        private RockLook _look;    // null: this sprite has no extra parts
        private SpriteRenderer _cracks;
        private SpriteRenderer _tail;

        /// <summary>The crack overlay, hidden until something shows it. Null when the rock's sprite has none.</summary>
        public SpriteRenderer Cracks
        {
            get
            {
                Dress();
                return _look != null && _look.Prime != null ? _cracks : null;
            }
        }

        private void Awake()
        {
            Dress();
        }

        private void OnEnable()
        {
            _rock.Broken += Shatter;
        }

        private void OnDisable()
        {
            _rock.Broken -= Shatter;
        }

        // After Rock has moved
        private void LateUpdate()
        {
            Dress();
            AimTail();
        }

        /// <summary>Puts on the parts for the rock's current sprite. Does nothing when they're already on.</summary>
        public void Dress()
        {
            if (_rock == null)
            {
                _rock = GetComponent<Rock>();
                _body = GetComponent<SpriteRenderer>();
            }
            if (_body.sprite == _dressedAs) return;
            _dressedAs = _body.sprite;

            RockTypeDefinition type = _rock.RockType;
            _look = type != null ? type.LookFor(_body.sprite) : null;

            Show(ref _cracks, "Cracks", _look?.Prime, 1);
            if (_cracks != null) _cracks.enabled = false; // until the rock is primed

            Show(ref _tail, "Tail", _look != null ? type.Tail : null, -1);
            if (_look == null || type.Tail == null) return;
            _tail.color = type.TailTint;
            AimTail();
        }

        /// <summary>Leaves the rock's break pieces behind, flying apart from its centre.</summary>
        public void Shatter()
        {
            Dress();
            // a rock that splits leaves real rocks behind instead
            if (_look?.Pieces == null || _rock.RockType.SplitInto != null) return;

            for (int i = 0; i < _look.Pieces.Length; i++)
            {
                Vector2 offset = _look.PieceOffsets[i];
                SpriteRenderer piece = MakeSprite("RockPiece", null, 2);
                piece.sprite = _look.Pieces[i];
                piece.color = _rock.RockType.SpriteColor;
                piece.transform.position = transform.TransformPoint(offset);
                piece.transform.localScale = transform.lossyScale;
                piece.gameObject.AddComponent<RockPiece>().Launch(
                    offset.normalized * _pieceSpeed, Random.Range(-_pieceSpinDeg, _pieceSpinDeg), _pieceSeconds);
            }
        }

        // The rock falls toward the planet, so its tail points away from it
        private void AimTail()
        {
            if (_tail == null || !_tail.enabled) return;
            if (s_planet == null) s_planet = FindAnyObjectByType<PlanetHealth>();
            Vector2 planet = s_planet != null ? (Vector2)s_planet.transform.position : Vector2.zero;
            Vector2 away = ((Vector2)transform.position - planet).normalized;
            if (away == Vector2.zero) return;
            _tail.transform.localPosition = away * _rock.RockType.TailOffset;
            _tail.transform.rotation = Quaternion.LookRotation(Vector3.forward, away);
        }

        private void Show(ref SpriteRenderer part, string partName, Sprite sprite, int order)
        {
            if (part == null)
            {
                if (sprite == null) return;
                part = MakeSprite(partName, transform, order);
            }
            part.sprite = sprite;
            part.enabled = sprite != null;
        }

        private SpriteRenderer MakeSprite(string partName, Transform parent, int order)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(parent, false);
            part.sharedMaterial = _body.sharedMaterial;
            part.sortingLayerID = _body.sortingLayerID;
            part.sortingOrder = _body.sortingOrder + order;
            return part;
        }
    }
}
