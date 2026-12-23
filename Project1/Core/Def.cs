using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Project1.Core;

public abstract class Def : Inspectable
{
    public string Name;
    string _label;
    public override string LabelReadable => this._label;
    static readonly Dictionary<string, Def> Database = [];
    static public IEnumerable<Def> All => Database.Values;
    internal Def()
    {

    }
    protected Def(string name)
    {
        this._label = name;
        this.Name = $"{this.GetType().Name}:{name.Replace(" ", "")}";
    }
    public virtual IEnumerable<string> ConfigErrors() { yield break; }
    /// <summary>
    /// TODO use attribute
    /// </summary>
    /// <param name="defOfType"></param>
    public static void Register(Type defOfType)
    {
        var fields = defOfType.GetFields().Select(f => f.GetValue(null) as Def);
        if (fields.Any(f => f is null))
            throw new ArgumentException($"{defOfType} contains fields other than type {nameof(Def)}");
        Register(fields);
    }
    public static void Register(IEnumerable<Def> defs)
    {
        foreach (var d in defs)
            Register(d);
    }
    static public void Register(Def def)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(def.Name);
        if (Database.ContainsKey(def.Name))
            throw new Exception($"Def {def} already exists");
    
        Database.Add(def.Name, def);
    }

    static public Def GetDef(BinaryReader r)
    {
        return GetDef(r.ReadString());
    }
    static public Def GetDef(string defName)
    {
        if (defName == null || string.IsNullOrEmpty(defName) || string.IsNullOrWhiteSpace(defName))
            return null;
        if (Database.TryGetValue(defName, out var result))
            return result;
        Log.Warning($"def \"{defName}\" does not exist");
        return null;
    }

    static public T Get<T>(IDataReader r) where T : Def
    {
        return Get<T>(r.ReadString());
    }
    static public T Get<T>(string defName) where T : Def
    {
        if (TryGetDef<T>(defName) is not T def)
        {
            //throw new Exception($"def \"{defName}\" does not exist");
            //Log.Warning($"def \"{defName}\" does not exist");
            return null;
        }
        return def;
    }
    static public Def Get(string defName)
    {
        if (TryGetDef(defName) is not Def def)
        {
            return null;
        }
        return def;
    }
    static public T TryGetDef<T>(string defName) where T : Def
    {
        //if (defName == null || string.IsNullOrEmpty(defName) || string.IsNullOrWhiteSpace(defName))
        //    throw new Exception();
        if (Database.TryGetValue(defName, out var result))
            return result as T;
        return null;
    }
    static public Def TryGetDef(string defName)
    {
        //if (defName == null || string.IsNullOrEmpty(defName) || string.IsNullOrWhiteSpace(defName))
        //    throw new Exception();
        if (Database.TryGetValue(defName, out var result))
            return result;
        return null;
    }

    public virtual void PostLoad() { }
    public override string ToString() => this.Name;
    public SaveTag Save(string name = "")
    {
        return this.Name.Save(name);
    }
    
    public void Save(SaveTag tag, string name = "")
    {
        tag.Add(this.Name.Save(name));
    }
    public void Write(IDataWriter w)
    {
        w.Write(this.Name);
    }
    public void Write(BinaryWriter w)
    {
        w.Write(this.Name);
    }
    internal static IEnumerable<T> Get<T>() where T: Def
    {
        return Database.Values.OfType<T>();
    }
    internal static IEnumerable<Def> Get(Type deftype)
    {
        return Database.Values.Where(d => d.GetType().IsAssignableFrom(deftype));
    }

    internal static void ValidateAll()
    {
        List<string> errors = [];

        foreach (Def def in Database.Values)
        {
            foreach (string error in def.ConfigErrors())
                errors.Add($"{def.Name}: {error}");
        }

        if (errors.Count > 0)
            throw new InvalidOperationException(
                $"Definition validation failed:\n{string.Join("\n", errors)}");
    }

}
