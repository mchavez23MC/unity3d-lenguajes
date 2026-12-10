using UnityEngine;

[DisallowMultipleComponent]
public sealed class Carrera : MonoBehaviour
{
    [SerializeField] private Circuito circuito;
    [SerializeField] private Transform carro;
    [SerializeField] private Transform chasis;
    [SerializeField, Tooltip("Ruedas delanteras primero.")] private Transform[] ruedas = System.Array.Empty<Transform>();
    [SerializeField] private Camera camara;
    [SerializeField] private Transform anclajeCockpit;
    [SerializeField] private Renderer cabezaPiloto;
    [SerializeField] private LayerMask barreras;
    [SerializeField, Min(1)] private int vueltas = 3;

    private const float VelocidadMaxima = 47f;
    private const float VelocidadEnArena = 15f;
    private const float VelocidadEnReversa = 9f;
    private const float RadioRueda = 0.36f;
    private static readonly Vector3 SemidimensionesCarro = new Vector3(1f, 0.44f, 2.73f);
    private static readonly Color Fondo = new Color(0.06f, 0.07f, 0.08f, 0.84f);
    private static readonly Color Texto = new Color(0.96f, 0.96f, 0.95f);
    private static readonly Color Secundario = new Color(0.76f, 0.77f, 0.78f);

    private struct EstadoCarro
    {
        public Vector3 Posicion;
        public Quaternion Rotacion;
        public float Giro;
        public float Inclinacion;
        public float Rodaje;
    }

    private EstadoCarro estado;
    private EstadoCarro estadoAnterior;
    private Quaternion rumboCamara;
    private float campoExterior;
    private float cercaExterior;
    private float lejosExterior;
    private bool vistaCockpit;
    private float velocidad;
    private float tiempo;
    private int vueltasCompletadas;
    private int siguienteControl;
    private bool enCarrera;
    private bool termino;
    private bool controlOmitido;
    private Quaternion[] orientacionesRuedas;

    private void Awake()
    {
        campoExterior = camara.fieldOfView;
        cercaExterior = camara.nearClipPlane;
        lejosExterior = camara.farClipPlane;

        orientacionesRuedas = new Quaternion[ruedas.Length];
        for (int i = 0; i < ruedas.Length; i++)
            orientacionesRuedas[i] = ruedas[i].localRotation;
    }

    private void Start() => Reiniciar();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
            CambiarVista();

        if (Input.GetKeyDown(KeyCode.R) || (termino && Input.GetKeyDown(KeyCode.Return)))
            Reiniciar();
    }

    private void CambiarVista()
    {
        vistaCockpit = !vistaCockpit;
        AplicarVista();
    }

    private void FixedUpdate()
    {
        if (termino)
        {
            estadoAnterior = estado;
            return;
        }

        float acelerador = (Pulsada(KeyCode.W, KeyCode.UpArrow) ? 1f : 0f)
            - (Pulsada(KeyCode.S, KeyCode.DownArrow) ? 1f : 0f);
        float direccion = (Pulsada(KeyCode.D, KeyCode.RightArrow) ? 1f : 0f)
            - (Pulsada(KeyCode.A, KeyCode.LeftArrow) ? 1f : 0f);
        Avanzar(acelerador, direccion, Input.GetKey(KeyCode.Space), Time.fixedDeltaTime);
    }

    private void Avanzar(float acelerador, float direccion, bool freno, float delta)
    {
        estadoAnterior = estado;
        enCarrera |= acelerador > 0f;
        if (enCarrera)
            tiempo += delta;

        Vector3 origen = estado.Posicion;
        bool asfalto = circuito.EnAsfalto(origen);
        float maxima = asfalto ? VelocidadMaxima : VelocidadEnArena;
        float objetivo = acelerador * (acelerador >= 0f ? maxima : VelocidadEnReversa);
        float empuje = acelerador == 0f ? (asfalto ? 4f : 16f) : 13f;
        if (freno || acelerador * velocidad < 0f)
        {
            objetivo = 0f;
            empuje = 27f;
        }

        velocidad = Mathf.MoveTowards(velocidad, objetivo, empuje * delta);
        estado.Giro = Mathf.MoveTowards(estado.Giro, direccion, 7f * delta);
        float rapidez = Mathf.Abs(velocidad);
        float tasaDeGiro = Mathf.Lerp(100f, 66f, rapidez / VelocidadMaxima) *
            Mathf.InverseLerp(0f, 7f, rapidez);
        float angulo = estado.Giro * tasaDeGiro * Mathf.Sign(velocidad) * delta;
        Quaternion rotacion = estado.Rotacion * Quaternion.Euler(0f, angulo, 0f);
        Vector3 movimiento = Quaternion.Slerp(estado.Rotacion, rotacion, 0.5f) *
            Vector3.forward * (velocidad * delta);

        if (movimiento.sqrMagnitude > 0f && Physics.BoxCast(origen + Vector3.up * 0.46f,
            SemidimensionesCarro, movimiento.normalized, out RaycastHit impacto, rotacion,
            movimiento.magnitude + 0.05f, barreras, QueryTriggerInteraction.Ignore))
        {
            movimiento = movimiento.normalized * Mathf.Max(0f, impacto.distance - 0.05f);
            velocidad = 0f;
        }

        estado.Posicion = origen + movimiento;
        estado.Rotacion = rotacion;
        estado.Inclinacion = -estado.Giro * Mathf.InverseLerp(0f, 25f, rapidez) * 2.5f;
        float recorrido = Vector3.Dot(movimiento, rotacion * Vector3.forward);
        estado.Rodaje = Mathf.Repeat(estado.Rodaje + recorrido * Mathf.Rad2Deg / RadioRueda, 360f);

        if (enCarrera)
            RegistrarAvance(origen, estado.Posicion);
    }

    private void ActualizarRuedas(float rodaje, float giro)
    {
        for (int i = 0; i < ruedas.Length; i++)
        {
            Transform rueda = ruedas[i];
            Vector3 eje = rueda.parent.InverseTransformDirection(chasis.right);
            Vector3 vertical = rueda.parent.InverseTransformDirection(chasis.up);
            Quaternion rotacion = Quaternion.AngleAxis(rodaje, eje);
            Quaternion direccion = Quaternion.AngleAxis(i < 2 ? giro * 16f : 0f, vertical);
            rueda.localRotation = direccion * rotacion * orientacionesRuedas[i];
        }
    }

    private void RegistrarAvance(Vector3 origen, Vector3 destino)
    {
        if (!circuito.CruzaControl(siguienteControl, origen, destino, out bool fueraDePista))
        {
            controlOmitido |= fueraDePista;
            return;
        }

        controlOmitido = false;
        siguienteControl++;
        if (siguienteControl < circuito.NumeroDeControles)
            return;

        siguienteControl = 0;
        vueltasCompletadas++;
        if (vueltasCompletadas == vueltas)
        {
            termino = true;
            velocidad = 0f;
        }
    }

    private void LateUpdate()
    {
        // El carro y la cámara usan la misma pose interpolada en cada fotograma.
        float fraccion = Mathf.Clamp01((float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
        DibujarCarro(fraccion);
        rumboCamara = Quaternion.Slerp(rumboCamara, carro.rotation, 1f - Mathf.Exp(-8f * Time.deltaTime));
        ColocarCamara();
    }

    private void DibujarCarro(float fraccion)
    {
        carro.SetPositionAndRotation(Vector3.Lerp(estadoAnterior.Posicion, estado.Posicion, fraccion),
            Quaternion.Slerp(estadoAnterior.Rotacion, estado.Rotacion, fraccion));
        float inclinacion = Mathf.Lerp(estadoAnterior.Inclinacion, estado.Inclinacion, fraccion);
        chasis.localRotation = Quaternion.Euler(0f, 0f, inclinacion);
        ActualizarRuedas(Mathf.LerpAngle(estadoAnterior.Rodaje, estado.Rodaje, fraccion),
            Mathf.Lerp(estadoAnterior.Giro, estado.Giro, fraccion));
    }

    private void ColocarCamara()
    {
        if (vistaCockpit)
        {
            camara.transform.SetPositionAndRotation(anclajeCockpit.position, anclajeCockpit.rotation);
            return;
        }

        Vector3 posicion = carro.position + rumboCamara * new Vector3(0f, 3.55f, -7.45f);
        Vector3 objetivo = carro.position + rumboCamara * new Vector3(0f, 0.85f, 6.5f);
        camara.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(objetivo - posicion));
    }

    private void AplicarVista()
    {
        cabezaPiloto.enabled = !vistaCockpit;
        camara.fieldOfView = vistaCockpit ? 68f : campoExterior;
        camara.nearClipPlane = vistaCockpit ? 0.08f : cercaExterior;
        camara.farClipPlane = vistaCockpit ? 1800f : lejosExterior;
        ColocarCamara();
    }

    private void Reiniciar()
    {
        Transform salida = circuito.Salida;
        estado = new EstadoCarro { Posicion = salida.position, Rotacion = salida.rotation };
        estadoAnterior = estado;
        velocidad = tiempo = 0f;
        vueltasCompletadas = siguienteControl = 0;
        enCarrera = termino = controlOmitido = false;
        DibujarCarro(1f);
        rumboCamara = salida.rotation;
        AplicarVista();
    }

    private void OnGUI()
    {
        float escala = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float ancho = Screen.width / escala;
        float alto = Screen.height / escala;
        Matrix4x4 matriz = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));

        if (termino)
        {
            Panel(new Rect(0, 0, ancho, alto), new Color(0f, 0f, 0f, 0.42f));
            Rect tarjeta = new Rect(ancho * 0.5f - 152, alto * 0.5f - 98, 304, 196);
            Panel(tarjeta, Fondo);
            Etiqueta(new Rect(tarjeta.x, tarjeta.y + 23, tarjeta.width, 37), "Carrera terminada",
                26, Texto, TextAnchor.MiddleCenter);
            Etiqueta(new Rect(tarjeta.x, tarjeta.y + 69, tarjeta.width, 30), TiempoFormateado(),
                22, Secundario, TextAnchor.MiddleCenter);
            if (GUI.Button(new Rect(tarjeta.x + 42, tarjeta.y + 124, 220, 38), "Volver a correr  ·  Enter"))
                Reiniciar();
        }
        else
        {
            Panel(new Rect(20, 20, 132, 62), Fondo);
            Etiqueta(new Rect(32, 25, 108, 23), $"Vuelta  {vueltasCompletadas + 1}/{vueltas}", 15, Texto);
            Etiqueta(new Rect(32, 47, 108, 27), TiempoFormateado(), 19, Secundario);

            Panel(new Rect(ancho - 137, alto - 66, 117, 46), Fondo);
            Etiqueta(new Rect(ancho - 135, alto - 66, 59, 46),
                Mathf.RoundToInt(Mathf.Abs(velocidad) * 3.6f).ToString(), 27, Texto, TextAnchor.MiddleRight);
            Etiqueta(new Rect(ancho - 69, alto - 64, 47, 46), "km/h", 14, Secundario);

            if (controlOmitido)
            {
                Panel(new Rect(ancho * 0.5f - 138, 20, 276, 34), Fondo);
                Etiqueta(new Rect(ancho * 0.5f - 138, 20, 276, 34), "Regresa al punto que saltaste",
                    15, Texto, TextAnchor.MiddleCenter);
            }
        }

        GUI.matrix = matriz;
    }

    private string TiempoFormateado()
    {
        int decimas = Mathf.FloorToInt(tiempo * 10f);
        return $"{decimas / 600:00}:{decimas / 10 % 60:00}.{decimas % 10}";
    }

    private static bool Pulsada(KeyCode primera, KeyCode segunda) => Input.GetKey(primera) || Input.GetKey(segunda);

    private static void Panel(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private static void Etiqueta(Rect rect, string texto, int tamano, Color color,
        TextAnchor alineacion = TextAnchor.MiddleLeft)
    {
        GUIStyle estilo = new GUIStyle(GUI.skin.label)
        {
            alignment = alineacion,
            fontSize = tamano,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        estilo.normal.textColor = color;
        GUI.Label(rect, texto, estilo);
    }
}
