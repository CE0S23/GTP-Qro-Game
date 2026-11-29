using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Policía (GDD §4.9). Percibe al jugador de dos formas:
    /// 1) Cono de visión (linterna): distancia, ángulo y línea de visión; los obstáculos lo cubren.
    /// 2) Cercanía: en un radio alrededor del policía te percibe aunque estés a su espalda (te oye o te ve de reojo).
    ///    El radio se reduce agachado y crece corriendo; pegado a él (radio de contacto) te detecta casi al instante.
    /// La sospecha se llena más rápido cuanto más cerca estás (antes eran 2 s fijos y tardaban demasiado).
    /// Comportamiento: Patrulla → Alerta (te encara y camina hacia ti) → Búsqueda (va a donde te vio por última vez
    /// y mira a los lados) → regresa a su ronda. Dibuja el cono recortado por obstáculos y el anillo de cercanía.
    /// </summary>
    public sealed class PoliceVisionCone : ThreatDetector
    {
        public enum Mode { Patrulla, Alerta, Busqueda }

        [SerializeField, Min(1f)] private float viewDistance = 7f;
        [SerializeField, Range(10f, 180f)] private float viewAngle = 70f;
        [SerializeField] private float eyeHeight = 0.2f;
        [Tooltip("Altura del centro del policía sobre el suelo (la raíz está a 1 m).")]
        [SerializeField] private float rootHeight = 1f;
        [Tooltip("Altura (sobre el suelo) a la que se dibujan el cono y el anillo: por encima de banquetas y marcas.")]
        [SerializeField] private float drawHeight = 0.13f;
        [SerializeField] private MeshFilter coneMeshFilter;
        [SerializeField] private MeshFilter proximityMeshFilter;
        [SerializeField, Range(6, 60)] private int coneSegments = 24;
        [SerializeField] private Color calmColor = new Color(1f, 0.9f, 0.2f, 0.28f);
        [SerializeField] private Color alertColor = new Color(1f, 0.15f, 0.1f, 0.45f);
        [SerializeField] private Color searchColor = new Color(1f, 0.55f, 0.1f, 0.34f);
        [SerializeField] private string proximityCaughtMessage = "¡Pasaste pegado a un policía y te agarró!";

        private const int RingSegments = 40;

        private float farTime = 1.1f, nearTime = 0.35f, touchTime = 0.15f;
        private float proximityRadius = 2.6f, touchRadius = 1.4f;
        private float investigateSpeed = 3.2f, searchTime = 3f;

        private readonly NavSteering nav = new NavSteering(0.3f);
        private PatrolRoute patrol;
        private Rigidbody body;
        private Mesh coneMesh, ringMesh;
        private Vector3[] vertices, ringVertices;
        private Color[] colors, ringColors;
        private TextMesh indicatorText;

        private Mode mode;
        private Vector3 lastSeen;
        private bool arrived;
        private float arriveDeadline, searchEnd, searchBaseYaw;
        private bool lastByProximity;
        private float lastDistance = float.MaxValue;

        public Mode CurrentMode => mode;
        public bool IsInvestigating => mode != Mode.Patrulla;
        /// <summary>Radio de cercanía actual (depende de si el jugador va agachado, caminando o corriendo).</summary>
        public float CurrentProximityRadius { get; private set; }

        public void Configure(float distance, float angle, MeshFilter meshFilter, MeshFilter proximityFilter = null)
        {
            viewDistance = distance;
            viewAngle = angle;
            coneMeshFilter = meshFilter;
            proximityMeshFilter = proximityFilter;
        }

        private void Awake()
        {
            patrol = GetComponent<PatrolRoute>();
            body = GetComponent<Rigidbody>();
            CurrentProximityRadius = proximityRadius;

            if (coneMeshFilter != null)
            {
                coneMesh = new Mesh { name = "ConoVision" };
                coneMesh.MarkDynamic();
                vertices = new Vector3[coneSegments + 2];
                colors = new Color[vertices.Length];
                var triangles = new int[coneSegments * 3];
                for (int i = 0; i < coneSegments; i++)
                {
                    triangles[i * 3] = 0;
                    triangles[i * 3 + 1] = i + 1;
                    triangles[i * 3 + 2] = i + 2;
                }
                coneMesh.vertices = vertices;
                coneMesh.triangles = triangles;
                coneMeshFilter.sharedMesh = coneMesh;
            }

            if (proximityMeshFilter != null)
            {
                // Disco suave: centro transparente → anillo interior → borde marcado.
                ringMesh = new Mesh { name = "AnilloCercania" };
                ringMesh.MarkDynamic();
                ringVertices = new Vector3[1 + RingSegments * 2];
                ringColors = new Color[ringVertices.Length];
                var tris = new int[RingSegments * 9];
                for (int i = 0; i < RingSegments; i++)
                {
                    int a = 1 + i, b = 1 + (i + 1) % RingSegments;
                    int oa = a + RingSegments, ob = b + RingSegments;
                    int t = i * 9;
                    tris[t] = 0; tris[t + 1] = a; tris[t + 2] = b;
                    tris[t + 3] = a; tris[t + 4] = oa; tris[t + 5] = ob;
                    tris[t + 6] = a; tris[t + 7] = ob; tris[t + 8] = b;
                }
                ringMesh.vertices = ringVertices;
                ringMesh.triangles = tris;
                proximityMeshFilter.sharedMesh = ringMesh;
            }
        }

        protected override void Start()
        {
            base.Start();
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                GameConfig c = gm.Config;
                farTime = c.policeFarDetectionTime;
                nearTime = c.policeNearDetectionTime;
                touchTime = c.policeTouchDetectionTime;
                proximityRadius = c.policeProximityRadius;
                touchRadius = c.policeTouchRadius;
                investigateSpeed = c.policeInvestigateSpeed;
                searchTime = c.policeSearchTime;
            }
            CurrentProximityRadius = proximityRadius;
            if (AlertIndicator != null) indicatorText = AlertIndicator.GetComponent<TextMesh>();
        }

        private float ProximityRadiusFor(PlayerStealth player) =>
            Mathf.Max(touchRadius, proximityRadius * player.DetectionRangeMultiplier);

        protected override bool CanSee(PlayerStealth player)
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            lastDistance = dist;

            // Cercanía: aunque estés a su espalda (si no hay una pared en medio).
            lastByProximity = dist <= ProximityRadiusFor(player);
            if (lastByProximity) return HasLineOfSight(eye, player);

            float range = viewDistance * player.DetectionRangeMultiplier;
            if (dist > range) return false;
            if (Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f) return false;
            return HasLineOfSight(eye, player);
        }

        protected override float SecondsToDetect(PlayerStealth player)
        {
            if (lastDistance <= touchRadius) return touchTime;
            if (lastByProximity) return nearTime;
            float near = ProximityRadiusFor(player);
            float range = viewDistance * player.DetectionRangeMultiplier;
            float t = Mathf.InverseLerp(near, range, lastDistance);
            float seconds = Mathf.Lerp(nearTime, farTime, t);
            return player.Movement != null && player.Movement.IsCrouching ? seconds * 1.2f : seconds;
        }

        protected override string CaughtMessage => lastByProximity ? proximityCaughtMessage : caughtMessage;

        protected override void OnNoticed(PlayerStealth player)
        {
            GameAudio.PlayAt(SoundKeys.PoliceAlert, transform.position, 0.9f);
        }

        protected override bool IndicatorVisible => base.IndicatorVisible || mode == Mode.Busqueda;

        protected override void Update()
        {
            base.Update();

            PlayerStealth player = PlayerStealth.Current;
            CurrentProximityRadius = player != null ? ProximityRadiusFor(player) : proximityRadius;

            if (SeesPlayer && player != null)
            {
                mode = Mode.Alerta;
                lastSeen = player.transform.position;
                Vector3 look = lastSeen - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 360f * Time.deltaTime);
            }
            else if (mode == Mode.Alerta && (GameManager.Instance == null || GameManager.Instance.State == GameState.Exploracion))
            {
                StartSearch();
            }

            if (patrol != null) patrol.Hold = mode != Mode.Patrulla;
            UpdateIndicator();
        }

        private void StartSearch()
        {
            mode = Mode.Busqueda;
            arrived = false;
            arriveDeadline = Time.time + 6f;
            nav.Invalidate();
            GameAudio.PlayAt(SoundKeys.PoliceRadio, transform.position, 0.7f);
        }

        private void EndSearch()
        {
            mode = Mode.Patrulla;
            nav.Invalidate();
        }

        private void FixedUpdate()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Exploracion) return;

            if (mode == Mode.Alerta)
            {
                // Se acerca a arrestarte: así no basta con quedarse en el borde del cono.
                MoveTowards(lastSeen, investigateSpeed, 0.9f, false);
            }
            else if (mode == Mode.Busqueda)
            {
                if (!arrived)
                {
                    arrived = MoveTowards(lastSeen, investigateSpeed, 0.5f, true) || Time.time >= arriveDeadline;
                    if (arrived)
                    {
                        searchEnd = Time.time + searchTime;
                        searchBaseYaw = transform.eulerAngles.y;
                    }
                }
                else
                {
                    float elapsed = searchTime - (searchEnd - Time.time);
                    float yaw = searchBaseYaw + Mathf.Sin(elapsed * 2.1f) * 75f;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 200f * Time.fixedDeltaTime);
                    if (Time.time >= searchEnd) EndSearch();
                }
            }
        }

        /// <summary>Avanza hacia el punto por el NavMesh. Devuelve true si ya llegó (a menos de <paramref name="stop"/>).</summary>
        private bool MoveTowards(Vector3 target, float speed, float stop, bool face)
        {
            Vector3 position = body != null ? body.position : transform.position;
            target.y = position.y;
            Vector3 to = target - position;
            float distance = to.magnitude;
            if (distance <= stop) return true;

            Vector3 dir = nav.DirectionTo(position, target);
            if (dir == Vector3.zero) dir = to / distance;
            Vector3 next = position + dir * Mathf.Min(speed * Time.fixedDeltaTime, distance - stop);
            if (body != null && body.isKinematic) body.MovePosition(next);
            else transform.position = next;
            if (face)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 360f * Time.fixedDeltaTime);
            return false;
        }

        protected override void ResetSuspicion()
        {
            base.ResetSuspicion();
            mode = Mode.Patrulla;
            nav.Invalidate();
        }

        private void UpdateIndicator()
        {
            if (indicatorText == null) return;
            bool alert = Suspicion01 > 0f;
            string text = alert ? "!" : "?";
            if (indicatorText.text != text) indicatorText.text = text;
            indicatorText.color = alert ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.8f, 0.2f);
        }

        private Color CurrentColor()
        {
            Color baseColor = mode == Mode.Busqueda ? searchColor : calmColor;
            return Color.Lerp(baseColor, alertColor, Suspicion01);
        }

        private void LateUpdate()
        {
            float groundY = transform.position.y - rootHeight + drawHeight;
            Color color = CurrentColor();

            if (coneMesh != null)
            {
                // Vértices en espacio local del objeto del cono; solo los obstáculos (no las personas) lo recortan.
                Transform coneTransform = coneMeshFilter.transform;
                Vector3 origin = transform.position + Vector3.up * eyeHeight;
                Vector3 flat = new Vector3(transform.position.x, groundY, transform.position.z);
                vertices[0] = coneTransform.InverseTransformPoint(flat);
                colors[0] = color;
                float half = viewAngle * 0.5f;
                for (int i = 0; i <= coneSegments; i++)
                {
                    float angle = -half + viewAngle * i / coneSegments;
                    Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * transform.forward;
                    float dist = BlockingDistance(origin, dir, viewDistance);
                    vertices[i + 1] = coneTransform.InverseTransformPoint(flat + dir * dist);
                    colors[i + 1] = new Color(color.r, color.g, color.b, color.a * 0.35f);
                }
                coneMesh.vertices = vertices;
                coneMesh.colors = colors;
                coneMesh.RecalculateBounds();
            }

            if (ringMesh != null)
            {
                Transform ringTransform = proximityMeshFilter.transform;
                Vector3 center = new Vector3(transform.position.x, groundY - 0.01f, transform.position.z);
                float r = CurrentProximityRadius;
                ringVertices[0] = ringTransform.InverseTransformPoint(center);
                ringColors[0] = new Color(color.r, color.g, color.b, 0f);
                for (int i = 0; i < RingSegments; i++)
                {
                    float a = i * Mathf.PI * 2f / RingSegments;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    ringVertices[1 + i] = ringTransform.InverseTransformPoint(center + d * (r - 0.12f));
                    ringVertices[1 + RingSegments + i] = ringTransform.InverseTransformPoint(center + d * r);
                    ringColors[1 + i] = new Color(color.r, color.g, color.b, color.a * 0.3f);
                    ringColors[1 + RingSegments + i] = new Color(color.r, color.g, color.b, Mathf.Min(1f, color.a * 1.6f));
                }
                ringMesh.vertices = ringVertices;
                ringMesh.colors = ringColors;
                ringMesh.RecalculateBounds();
            }
        }

        private void OnDestroy()
        {
            if (coneMesh != null) Destroy(coneMesh);
            if (ringMesh != null) Destroy(ringMesh);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 left = Quaternion.AngleAxis(-viewAngle * 0.5f, Vector3.up) * transform.forward;
            Vector3 right = Quaternion.AngleAxis(viewAngle * 0.5f, Vector3.up) * transform.forward;
            Gizmos.DrawLine(transform.position, transform.position + left * viewDistance);
            Gizmos.DrawLine(transform.position, transform.position + right * viewDistance);
            Gizmos.color = new Color(1f, 0.5f, 0.1f);
            Gizmos.DrawWireSphere(transform.position, proximityRadius);
        }
    }
}
