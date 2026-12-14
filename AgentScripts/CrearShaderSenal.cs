using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Construye un grafo URP con nodos nativos del Shader Graph instalado.
public sealed class CrearShaderSenal
{
    const string Sg = "UnityEditor.ShaderGraph.";
    const string Urp = "UnityEditor.Rendering.Universal.ShaderGraph.";
    const string Ruta = "Assets/FICCT/SenalEvacuacion.shadergraph";
    const string RutaMaterial = "Assets/FICCT/Materiales/SenalEvacuacion.mat";
    const BindingFlags Miembro = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags Estatico = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    object grafo;

    public static object Generar() => new CrearShaderSenal().Construir();

    object Construir()
    {
        grafo = Crear(Sg + "GraphData");
        object objetivo = Crear(Urp + "UniversalTarget");
        Invocar(objetivo, "TrySetActiveSubTarget", Tipo(Urp + "UniversalLitSubTarget"));
        object colorBase = Bloque("BaseColor");
        object emision = Bloque("Emission");
        Invocar(grafo, "AddContexts");
        Invocar(grafo, "InitializeOutputs", Arreglo(Tipo(Sg + "Target"), objetivo),
            Arreglo(colorBase.GetType(), colorBase, emision));
        Type categoria = Tipo(Sg + "CategoryData");
        Invocar(grafo, "AddCategory", categoria.GetMethod("DefaultCategory", Estatico).Invoke(null, new object[] { null }));
        Escribir(grafo, "path", "FICCT");

        object verde = Propiedad("ColorShaderProperty", "Verde", "_ColorEmision", new Color(.12f, .83f, .42f), -1150, -370);
        object rojo = Propiedad("ColorShaderProperty", "Color bloqueado", "_ColorBloqueo", new Color(1, .08f, .06f), -1150, -210);
        object estado = Propiedad("Vector1ShaderProperty", "Estado (0 normal, 1 evacuación, 2 bloqueo)", "_EstadoRuta", 0f, -1150, -50);
        object intensidad = Propiedad("Vector1ShaderProperty", "Intensidad de emisión", "_Intensidad", 1.55f, -1150, 130);
        object frecuencia = Propiedad("Vector1ShaderProperty", "Velocidad de parpadeo", "_Frecuencia", 1.05f, -1150, 400);
        object uno = Constante(1, -1110, 545);
        object bajo = Constante(.27f, -1110, 680);

        object selectorRojo = Nodo("SubtractNode", -915, -15);
        Enlazar(estado, 0, selectorRojo, 0); Enlazar(uno, 0, selectorRojo, 1);
        object rojoLimitado = Nodo("SaturateNode", -710, -15);
        Enlazar(selectorRojo, 2, rojoLimitado, 0);
        object color = Nodo("LerpNode", -460, -295);
        Enlazar(verde, 0, color, 0); Enlazar(rojo, 0, color, 1); Enlazar(rojoLimitado, 1, color, 2);

        object tiempo = Nodo("TimeNode", -1130, 240);
        object periodo = Nodo("MultiplyNode", -915, 355);
        Enlazar(tiempo, 0, periodo, 0); Enlazar(frecuencia, 0, periodo, 1);
        object pulso = Nodo("FractionNode", -705, 355);
        Enlazar(periodo, 2, pulso, 0);
        object amplitud = Nodo("LerpNode", -490, 410);
        Enlazar(bajo, 0, amplitud, 0); Enlazar(uno, 0, amplitud, 1); Enlazar(pulso, 1, amplitud, 2);
        object enEmergencia = Nodo("SaturateNode", -700, 130);
        Enlazar(estado, 0, enEmergencia, 0);
        object parpadeo = Nodo("LerpNode", -240, 330);
        Enlazar(bajo, 0, parpadeo, 0); Enlazar(amplitud, 3, parpadeo, 1); Enlazar(enEmergencia, 1, parpadeo, 2);
        object potencia = Nodo("MultiplyNode", -28, 305);
        Enlazar(parpadeo, 3, potencia, 0); Enlazar(intensidad, 0, potencia, 1);
        object difusa = Nodo("MultiplyNode", 60, -220);
        Enlazar(color, 3, difusa, 0); Enlazar(bajo, 0, difusa, 1);
        object brillo = Nodo("MultiplyNode", 175, 150);
        Enlazar(color, 3, brillo, 0); Enlazar(potencia, 2, brillo, 1);
        var contexto = Leer(grafo, "fragmentContext");
        Escribir(contexto, "position", new Vector2(450, -90));
        var salidas = ((IEnumerable)Leer(contexto, "blocks")).Cast<object>().Select(b => Leer(b, "value")).ToArray();
        Enlazar(difusa, 2, salidas.Single(b => ReferenceEquals(Leer(b, "descriptor"), colorBase)), 0);
        Enlazar(brillo, 2, salidas.Single(b => ReferenceEquals(Leer(b, "descriptor"), emision)), 0);
        Invocar(grafo, "ValidateGraph");

        Type archivos = Tipo(Sg + "FileUtilities");
        var escribir = archivos.GetMethod("WriteShaderGraphToDisk", Estatico);
        if (escribir.Invoke(null, new[] { Ruta, grafo }) == null) throw new InvalidOperationException("No se guardó el grafo.");
        AssetDatabase.ImportAsset(Ruta, ImportAssetOptions.ForceSynchronousImport);
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Ruta);
        if (shader == null || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Shader Graph no importado o con errores.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        if (material == null)
        {
            material = new Material(shader) { name = "Señal de evacuación" };
            AssetDatabase.CreateAsset(material, RutaMaterial);
        }
        else material.shader = shader;
        material.SetColor("_ColorEmision", new Color(.12f, .83f, .42f));
        material.SetColor("_ColorBloqueo", new Color(1, .08f, .06f));
        material.SetFloat("_Intensidad", 1.55f);
        material.SetFloat("_Frecuencia", 1.05f);
        material.SetFloat("_EstadoRuta", 0);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return new { grafo = Ruta, material = RutaMaterial, shader = shader.name, propiedades = shader.GetPropertyCount() };
    }

    object Propiedad(string tipo, string nombre, string referencia, object valor, float x, float y)
    {
        object propiedad = Crear(Sg + "Internal." + tipo);
        Escribir(propiedad, "displayName", nombre);
        Escribir(propiedad, "overrideReferenceName", referencia);
        Escribir(propiedad, "value", valor);
        Invocar(grafo, "AddGraphInput", propiedad, -1);
        object nodo = Nodo("PropertyNode", x, y);
        Escribir(nodo, "property", propiedad);
        return nodo;
    }

    object Constante(float valor, float x, float y)
    {
        object nodo = Nodo("Vector1Node", x, y);
        MethodInfo buscar = nodo.GetType().GetMethods(Miembro).First(m => m.Name == "FindSlot" && m.IsGenericMethodDefinition);
        object slot = buscar.MakeGenericMethod(Tipo(Sg + "MaterialSlot")).Invoke(nodo, new object[] { 1 });
        Escribir(slot, "value", valor);
        return nodo;
    }

    object Nodo(string nombre, float x, float y)
    {
        object nodo = Crear(Sg + nombre);
        object estado = Leer(nodo, "drawState");
        Escribir(estado, "position", new Rect(x, y, 165, 84));
        Escribir(nodo, "drawState", estado);
        Invocar(grafo, "AddNode", nodo, true);
        return nodo;
    }

    void Enlazar(object origen, int salida, object destino, int entrada)
    {
        object a = Invocar(origen, "GetSlotReference", salida), b = Invocar(destino, "GetSlotReference", entrada);
        if (Invocar(grafo, "Connect", a, b) == null) throw new InvalidOperationException("Arista rechazada: " + origen + " → " + destino);
    }

    static Type Tipo(string nombre) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType(nombre)).FirstOrDefault(t => t != null) ?? throw new TypeLoadException(nombre);
    static object Crear(string nombre) => Activator.CreateInstance(Tipo(nombre), true);
    static object Bloque(string nombre) => Tipo(Sg + "BlockFields+SurfaceDescription").GetField(nombre, Estatico).GetValue(null);
    static Array Arreglo(Type tipo, params object[] elementos)
    {
        Array a = Array.CreateInstance(tipo, elementos.Length);
        for (int i = 0; i < elementos.Length; i++) a.SetValue(elementos[i], i);
        return a;
    }

    static object Leer(object obj, string nombre)
    {
        var tipo = obj.GetType();
        var p = tipo.GetProperty(nombre, Miembro);
        return p != null ? p.GetValue(obj) :
            (tipo.GetField(nombre, Miembro) ?? throw new MissingMemberException(tipo.Name, nombre)).GetValue(obj);
    }

    static void Escribir(object obj, string nombre, object valor)
    {
        var tipo = obj.GetType();
        var p = tipo.GetProperty(nombre, Miembro);
        if (p != null) p.SetValue(obj, valor);
        else (tipo.GetField(nombre, Miembro) ?? throw new MissingMemberException(tipo.Name, nombre)).SetValue(obj, valor);
    }

    static object Invocar(object obj, string nombre, params object[] argumentos)
    {
        var metodo = obj.GetType().GetMethods(Miembro).FirstOrDefault(m =>
            m.Name == nombre && !m.IsGenericMethod && m.GetParameters().Length == argumentos.Length &&
            m.GetParameters().Select((p, i) => argumentos[i] == null || p.ParameterType.IsInstanceOfType(argumentos[i])).All(x => x));
        return (metodo ?? throw new MissingMethodException(obj.GetType().Name, nombre)).Invoke(obj, argumentos);
    }
}
