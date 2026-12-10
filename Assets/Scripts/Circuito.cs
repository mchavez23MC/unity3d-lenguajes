using UnityEngine;

[DisallowMultipleComponent]
public sealed class Circuito : MonoBehaviour
{
    [SerializeField] private Vector3[] eje;
    [SerializeField] private int[] controles;
    [SerializeField] private float semiancho = 8f;
    [SerializeField] private Transform salida;

    public Transform Salida => salida;
    public int NumeroDeControles => controles.Length;

    public bool EnAsfalto(Vector3 posicion)
    {
        float limite = semiancho * semiancho;
        Vector3 inicio = eje[eje.Length - 1];
        foreach (Vector3 fin in eje)
        {
            Vector3 tramo = fin - inicio;
            float fraccion = Mathf.Clamp01(Vector3.Dot(posicion - inicio, tramo) / tramo.sqrMagnitude);
            if ((posicion - (inicio + tramo * fraccion)).sqrMagnitude <= limite)
                return true;
            inicio = fin;
        }

        return false;
    }

    public bool CruzaControl(int control, Vector3 origen, Vector3 destino, out bool fueraDePista)
    {
        int indice = controles[control];
        Vector3 centro = eje[indice];
        Vector3 direccion = (eje[(indice + 1) % eje.Length] -
            eje[(indice + eje.Length - 1) % eje.Length]).normalized;
        float antes = Vector3.Dot(origen - centro, direccion);
        float despues = Vector3.Dot(destino - centro, direccion);
        fueraDePista = false;
        if (antes >= 0f || despues < 0f)
            return false;

        Vector3 cruce = Vector3.Lerp(origen, destino, -antes / (despues - antes));
        float lateral = Mathf.Abs(Vector3.Dot(cruce - centro, Vector3.Cross(Vector3.up, direccion)));
        fueraDePista = lateral > semiancho + 1f && lateral < semiancho + 18f;
        return lateral <= semiancho + 1f;
    }
}
