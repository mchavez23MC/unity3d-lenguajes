using UnityEngine;

[DisallowMultipleComponent]
public sealed class Carrera : MonoBehaviour
{
    [SerializeField] private Transform carro;
    [SerializeField] private Transform chasis;
    [SerializeField] private Transform[] ruedas;
    [SerializeField] private Camera camara;
    [SerializeField] private Collider[] barreras;
    [SerializeField] private float lineaDeMeta = 1600f;
    [SerializeField] private Vector3 dimensionesCarro = new Vector3(1.27f, 0.5f, 2.26f);

    private const float LimiteLateral = 8.3f;
    private const float VelocidadMaxima = 47f;
    private const float Inicio = 8f;

    private float velocidad;
    private float giro;
    private float rotacionRuedas;
    private float tiempo;
    private bool enCarrera;
    private bool ganador;

    private static readonly Color Tinta = new Color(0.04f, 0.09f, 0.11f, 0.94f);
    private static readonly Color Texto = new Color(0.93f, 0.96f, 0.92f);
    private static readonly Color Menta = new Color(0.32f, 0.93f, 0.77f);
    private static readonly Color Suave = new Color(0.65f, 0.76f, 0.75f);

    private void Start() => Reiniciar();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) || (ganador && Input.GetKeyDown(KeyCode.Return)))
            Reiniciar();

        float acelerador = (Pulsada(KeyCode.W, KeyCode.UpArrow) ? 1f : 0f)
            - (Pulsada(KeyCode.S, KeyCode.DownArrow) ? 1f : 0f);
        float direccion = (Pulsada(KeyCode.D, KeyCode.RightArrow) ? 1f : 0f)
            - (Pulsada(KeyCode.A, KeyCode.LeftArrow) ? 1f : 0f);

        Avanzar(acelerador, direccion, Input.GetKey(KeyCode.Space), Time.deltaTime);
    }

    private void Avanzar(float acelerador, float direccion, bool freno, float delta)
    {
        if (ganador)
            return;

        enCarrera |= acelerador > 0f;
        if (enCarrera)
            tiempo += delta;

        float objetivo = acelerador >= 0f ? acelerador * VelocidadMaxima : acelerador * 9f;
        float empuje = acelerador == 0f ? 4f : 13f;
        if (freno || (acelerador < 0f && velocidad > 0f))
        {
            objetivo = 0f;
            empuje = 27f;
        }

        velocidad = Mathf.MoveTowards(velocidad, objetivo, empuje * delta);
        float giroObjetivo = direccion * Mathf.Lerp(43f, 24f, Mathf.Abs(velocidad) / VelocidadMaxima);
        giro = Mathf.MoveTowards(giro, giroObjetivo, 140f * delta);
        Quaternion rotacion = Quaternion.Euler(0f, giro, 0f);
        Vector3 origen = carro.position;
        Vector3 siguiente = origen + rotacion * Vector3.forward * (velocidad * delta);
        siguiente.x = Mathf.Clamp(siguiente.x, -LimiteLateral, LimiteLateral);
        siguiente.z = Mathf.Max(Inicio - 5f, siguiente.z);

        if (Choca(origen, siguiente, rotacion))
            velocidad = 0f;
        else
            carro.position = siguiente;

        carro.rotation = rotacion;
        chasis.localRotation = Quaternion.Euler(0f, 0f, -giro * Mathf.Clamp01(Mathf.Abs(velocidad) / 12f) * 0.11f);
        rotacionRuedas = Mathf.Repeat(rotacionRuedas + velocidad * delta * Mathf.Rad2Deg / 0.37f, 360f);
        foreach (Transform rueda in ruedas)
            rueda.localRotation = Quaternion.Euler(rotacionRuedas, 0f, 0f);

        if (origen.z < lineaDeMeta && carro.position.z >= lineaDeMeta)
        {
            ganador = true;
            velocidad = 0f;
        }
    }

    private bool Choca(Vector3 origen, Vector3 siguiente, Quaternion rotacion)
    {
        Vector3 desplazamiento = siguiente - origen;
        if (desplazamiento.sqrMagnitude < 0.000001f)
            return false;

        Vector3 centro = origen + Vector3.up * 0.62f;
        foreach (Collider barrera in barreras)
        {
            Bounds zona = barrera.bounds;
            if (Mathf.Abs(zona.center.z - origen.z) > zona.extents.z + dimensionesCarro.z + desplazamiento.magnitude + 0.5f)
                continue;

            Vector3 contactoActual = zona.ClosestPoint(centro);
            Vector3 contactoSiguiente = zona.ClosestPoint(centro + desplazamiento);
            if ((contactoSiguiente - centro - desplazamiento).sqrMagnitude >
                (contactoActual - centro).sqrMagnitude)
                continue;

            Vector3 avance = desplazamiento.normalized;
            if (Physics.BoxCast(centro, dimensionesCarro, avance, out _,
                rotacion, desplazamiento.magnitude + 0.04f, 1 << barrera.gameObject.layer))
                return true;

            if (Physics.CheckBox(centro + desplazamiento, dimensionesCarro, rotacion, 1 << barrera.gameObject.layer))
                return true;
        }
        return false;
    }

    private void LateUpdate()
    {
        float mezcla = 1f - Mathf.Exp(-7f * Time.deltaTime);
        camara.transform.position = Vector3.Lerp(camara.transform.position, PosicionCamara(), mezcla);
        camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation, RotacionCamara(), mezcla);
        camara.fieldOfView = Mathf.Lerp(camara.fieldOfView, 61f + Mathf.Abs(velocidad) * 0.12f, mezcla);
    }

    private Vector3 PosicionCamara() => carro.position + new Vector3(-giro * 0.024f, 4.45f, -8.5f);

    private Quaternion RotacionCamara() => Quaternion.LookRotation(
        carro.position + new Vector3(giro * 0.08f, 1.3f, 13f) - camara.transform.position);

    private void Reiniciar()
    {
        carro.SetPositionAndRotation(new Vector3(0f, 0f, Inicio), Quaternion.identity);
        chasis.localRotation = Quaternion.identity;
        velocidad = giro = tiempo = rotacionRuedas = 0f;
        enCarrera = ganador = false;
        camara.transform.position = PosicionCamara();
        camara.transform.rotation = RotacionCamara();
        camara.fieldOfView = 61f;
        foreach (Transform rueda in ruedas)
            rueda.localRotation = Quaternion.identity;
    }

    private void OnGUI()
    {
        float escala = Mathf.Min(Screen.width / 1100f, Screen.height / 660f);
        float ancho = Screen.width / escala;
        float alto = Screen.height / escala;
        Matrix4x4 matriz = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));

        if (ganador)
        {
            Panel(new Rect(0, 0, ancho, alto), new Color(0.02f, 0.06f, 0.07f, 0.72f));
            Rect tarjeta = new Rect(ancho * 0.5f - 220, alto * 0.5f - 126, 440, 252);
            Panel(tarjeta, Tinta);
            Panel(new Rect(tarjeta.x, tarjeta.y, tarjeta.width, 4), Menta);
            Etiqueta(new Rect(tarjeta.x, tarjeta.y + 23, tarjeta.width, 27), "META CRUZADA", 16, Menta, TextAnchor.MiddleCenter);
            Etiqueta(new Rect(tarjeta.x, tarjeta.y + 52, tarjeta.width, 78), "¡Ganaste!", 52, Texto, TextAnchor.MiddleCenter);
            Etiqueta(new Rect(tarjeta.x, tarjeta.y + 130, tarjeta.width, 36), $"Tiempo   {tiempo:F1} s", 24, Suave, TextAnchor.MiddleCenter);

            GUIStyle boton = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(tarjeta.x + 88, tarjeta.y + 188, 264, 41), "Volver a correr  (Enter)", boton))
                Reiniciar();
        }
        else
        {
            Panel(new Rect(24, alto - 110, 155, 86), Tinta);
            Etiqueta(new Rect(40, alto - 104, 121, 46), $"{Mathf.RoundToInt(Mathf.Abs(velocidad) * 3.6f):000}", 36, Texto);
            Etiqueta(new Rect(42, alto - 59, 118, 26), "KM/H", 13, Menta);
        }

        GUI.matrix = matriz;
    }

    private static bool Pulsada(KeyCode primera, KeyCode segunda) => Input.GetKey(primera) || Input.GetKey(segunda);

    private static void Panel(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private static void Etiqueta(Rect rect, string texto, int tamano, Color color, TextAnchor alineacion = TextAnchor.MiddleLeft)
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
