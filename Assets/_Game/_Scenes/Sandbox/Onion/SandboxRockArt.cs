using System.Collections.Generic;
using KngChak.Combat;
using KngChak.Rocks;
using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>
    /// Sandbox preview of the rock art (#83). Dresses each rock the spawner makes: a random variant,
    /// glowing cracks while it's primed, a tail on comets, and pieces that fly apart when it breaks.
    /// The shared RockType assets keep their placeholder sprites.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the rocks moved and PrimeGlow picked its colour
    public class SandboxRockArt : MonoBehaviour
    {
        [SerializeField] private RockSpawner _spawner;
        [SerializeField] private SandboxRockType[] _types;

        [Header("Break pieces")]
        [SerializeField] private float _pieceSpeed = 7f;
        [SerializeField] private float _pieceSpinDeg = 240f;
        [SerializeField] private float _pieceSeconds = 0.8f; // until they have faded out

        private class Dressed
        {
            public Rock Rock;
            public SpriteRenderer Body, Prime;
            public Transform Tail;
            public float TailOffset;
        }

        private class Piece
        {
            public SpriteRenderer Sprite;
            public Vector2 Velocity;
            public float Spin, Left;
        }

        private readonly Dictionary<Rock, Dressed> _dressed = new Dictionary<Rock, Dressed>();
        private readonly List<Rock> _gone = new List<Rock>();
        private readonly List<Piece> _pieces = new List<Piece>();

        private void LateUpdate()
        {
            foreach (Rock rock in _spawner.ActiveRocks)
                if (!_dressed.ContainsKey(rock)) Dress(rock);

            foreach (var pair in _dressed)
            {
                if (pair.Key == null) _gone.Add(pair.Key);
                else Refresh(pair.Value);
            }
            foreach (Rock rock in _gone) _dressed.Remove(rock);
            _gone.Clear();

            MovePieces(Time.deltaTime);
        }

        private void Dress(Rock rock)
        {
            var art = System.Array.Find(_types, t => t.Type == rock.RockType);
            var dressed = new Dressed { Rock = rock };
            _dressed.Add(rock, dressed);
            if (art == null) return; // no final art for this type: keep the placeholder

            SandboxRockLook look = art.Looks[Random.Range(0, art.Looks.Length)];
            dressed.Body = rock.GetComponent<SpriteRenderer>();
            dressed.Body.sprite = look.Body;

            // fit the new sprite to the rock's size, as Rock does, so the hit circle stays the same in the world
            float width = look.Body.bounds.size.x;
            rock.transform.localScale = Vector3.one * (2f * rock.RockType.Size / width);
            if (rock.TryGetComponent(out CircleCollider2D hitCircle)) hitCircle.radius = width / 2f;

            dressed.Prime = AddSprite("Prime", rock.transform, look.Prime, dressed.Body, 1);
            dressed.Prime.enabled = false;
            if (art.Tail != null)
            {
                SpriteRenderer tail = AddSprite("Tail", rock.transform, art.Tail, dressed.Body, -1);
                tail.color = art.TailTint;
                dressed.Tail = tail.transform;
                dressed.TailOffset = art.TailOffset;
            }
            rock.Broken += () => Shatter(rock, look);
            Refresh(dressed);
        }

        private static void Refresh(Dressed dressed)
        {
            if (dressed.Body == null) return;

            // PrimeGlow tints the whole placeholder: move its colour (and blink) to the cracks, and give the stone its own back
            Color tint = dressed.Rock.RockType.Tint;
            bool lit = dressed.Rock.IsPrimed && dressed.Rock.GetComponent<PrimeGlow>() != null && dressed.Body.color != tint;
            dressed.Prime.enabled = lit;
            if (lit) dressed.Prime.color = dressed.Body.color;
            dressed.Body.color = tint;

            if (dressed.Tail != null) // it falls toward the planet at 0,0, so the tail points away from it
            {
                Vector2 away = ((Vector2)dressed.Rock.transform.position).normalized;
                dressed.Tail.localPosition = away * dressed.TailOffset;
                dressed.Tail.up = away;
            }
        }

        private void Shatter(Rock rock, SandboxRockLook look)
        {
            if (rock.RockType.SplitInto != null) return; // a cluster's pieces are the shards it splits into
            float scale = rock.transform.localScale.x;
            var body = rock.GetComponent<SpriteRenderer>();
            for (int i = 0; i < look.Pieces.Length; i++)
            {
                SpriteRenderer sprite = AddSprite("Piece", transform, look.Pieces[i], body, 2);
                sprite.color = rock.RockType.Tint;
                sprite.transform.position = rock.transform.position + (Vector3)(look.PieceOffsets[i] * scale);
                sprite.transform.localScale = Vector3.one * scale;
                _pieces.Add(new Piece
                {
                    Sprite = sprite,
                    Velocity = look.PieceOffsets[i].normalized * _pieceSpeed,
                    Spin = Random.Range(-_pieceSpinDeg, _pieceSpinDeg),
                    Left = _pieceSeconds,
                });
            }
        }

        private void MovePieces(float dt)
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = _pieces[i];
                piece.Left -= dt;
                if (piece.Left <= 0f)
                {
                    Destroy(piece.Sprite.gameObject);
                    _pieces.RemoveAt(i);
                    continue;
                }
                piece.Sprite.transform.position += (Vector3)(piece.Velocity * dt);
                piece.Sprite.transform.Rotate(0f, 0f, piece.Spin * dt);
                Color color = piece.Sprite.color;
                color.a = piece.Left / _pieceSeconds;
                piece.Sprite.color = color;
            }
        }

        private static SpriteRenderer AddSprite(string name, Transform parent, Sprite sprite, SpriteRenderer like, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = like.sharedMaterial;
            renderer.sortingLayerID = like.sortingLayerID;
            renderer.sortingOrder = like.sortingOrder + order;
            return renderer;
        }
    }
}
