using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OriTree.SimpleMMD
{
    public static class MmdMeshBuilder
    {
        internal static string[] MissingTargets(ShapeMapping[] rows, Mesh mesh)
        {
            var present = new HashSet<string>(rows.Where(r => r != null).Select(r => r.target));
            return LegacyMapping.Targets.Where(n => !present.Contains(n) &&
                (!mesh || mesh.GetBlendShapeIndex(n) < 0)).ToArray();
        }

        internal static void Plan(Mesh source, AvatarMMDSettings preset,
            out Dictionary<string,int> index, out Dictionary<string,ShapeMapping> edits, out List<string> appended)
        {
            if (!source || !source.isReadable) throw new ArgumentException("A readable source mesh is required.");
            if (preset == null || !preset.generate || preset.mappings == null)
                throw new ArgumentException("Enable expression generation and provide mappings.");

            index = new Dictionary<string,int>(StringComparer.Ordinal);
            for (int i=0; i<source.blendShapeCount; i++) index.Add(source.GetBlendShapeName(i), i);
            edits = new Dictionary<string,ShapeMapping>(StringComparer.Ordinal);
            appended = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in preset.mappings)
            {
                if (row == null || string.IsNullOrEmpty(row.target) || !seen.Add(row.target))
                    throw new ArgumentException("Target names must be unique and nonempty.");
                if (string.IsNullOrEmpty(row.first))
                {
                    if (row.overwrite || row.blend)
                        throw new ArgumentException(row.target + " - Choose a primary source or disable replacement and blending.");
                    continue;
                }
                bool exists = index.ContainsKey(row.target);
                if (exists && !row.overwrite) continue;
                Validate(source,index,row.target,row.first,row.firstPercent);
                if (row.blend) Validate(source,index,row.target,row.second,row.secondPercent);
                edits.Add(row.target,row);
                if (!exists) appended.Add(row.target);
            }
        }

        // Caller owns the returned transient mesh.
        public static Mesh Build(Mesh source, AvatarMMDSettings preset)
        {
            Plan(source, preset, out var index, out var edits, out var appended);
            var result = Object.Instantiate(source);
            try
            {
                result.name = source.name + " SimpleMMD";
                var temp = new Delta(source.vertexCount);
                var sum = new Delta(source.vertexCount);
                // Rebuild only when replacing an existing target. Keep all original slots stable.
                if (edits.Count > appended.Count)
                {
                    result.ClearBlendShapes();
                    for (int i=0; i<source.blendShapeCount; i++)
                    {
                        string name = source.GetBlendShapeName(i);
                        if (edits.TryGetValue(name,out var edit))
                            Generate(source,result,index,edit,temp,sum);
                        else for (int j=0; j<source.GetBlendShapeFrameCount(i); j++)
                        {
                            temp.Read(source,i,j);
                            temp.Add(result,name,source.GetBlendShapeFrameWeight(i,j));
                        }
                    }
                }
                foreach (var name in appended) Generate(source,result,index,edits[name],temp,sum);
                if (result.blendShapeCount != source.blendShapeCount + appended.Count)
                    throw new InvalidOperationException("Unexpected number of generated blend shapes.");
                return result;
            }
            catch { Object.DestroyImmediate(result); throw; }
        }

        internal static void Validate(Mesh source, Dictionary<string,int> index, string target, string name, float percent)
        {
            if (string.IsNullOrEmpty(name) || !index.TryGetValue(name,out int i))
                throw new ArgumentException(target + " - Missing input: " + name);
            if (float.IsNaN(percent) || float.IsInfinity(percent)) throw new ArgumentException(target);
            if (source.GetBlendShapeFrameCount(i)!=1 || source.GetBlendShapeFrameWeight(i,0)<=0)
                throw new NotSupportedException(target + " - Expected a single frame with positive weight: " + name);
        }

        static void Generate(Mesh src, Mesh dst, Dictionary<string,int> index, ShapeMapping row, Delta temp, Delta sum)
        {
            sum.LoadScaled(src,index[row.first],row.firstPercent);
            if (row.blend)
            {
                temp.LoadScaled(src,index[row.second],row.secondPercent);
                for (int k=0;k<sum.v.Length;k++)
                {
                    sum.v[k]+=temp.v[k]; sum.n[k]+=temp.n[k]; sum.t[k]+=temp.t[k];
                }
            }
            sum.Add(dst,row.target,100);
        }

        sealed class Delta
        {
            internal readonly Vector3[] v,n,t;
            internal Delta(int count) { v=new Vector3[count]; n=new Vector3[count]; t=new Vector3[count]; }
            internal void Read(Mesh mesh,int i,int j) => mesh.GetBlendShapeFrameVertices(i,j,v,n,t);
            internal void Add(Mesh mesh,string name,float weight) => mesh.AddBlendShapeFrame(name,weight,v,n,t);
            internal void LoadScaled(Mesh mesh,int i,float percent)
            {
                Read(mesh,i,0);
                float scale=percent/100f;
                for (int k=0;k<v.Length;k++) { v[k]*=scale; n[k]*=scale; t[k]*=scale; }
            }
        }
    }
}
