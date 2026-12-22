#:project ../../hpengine/HP1.Core/HP1.Core.csproj
// Run with the .NET 11 SDK from the workspace root using
// dotnet run --file Mobile/Tests/MeshBounds.cs -- game/System
using HP1.UEScript;
using System.Reflection;

var system = Path.GetFullPath(args.Single());
var catalog = new Hp1SkeletalMeshCatalog(system);
var ctor = typeof(UEMeshBounds).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
    null, [typeof(string), typeof(Hp1SkeletalMeshCatalog)], null)!;
long before = GC.GetAllocatedBytesForCurrentThread();
var original = new UEMeshBounds(system);
long middle = GC.GetAllocatedBytesForCurrentThread();
var shared = (UEMeshBounds)ctor.Invoke([system, catalog]);
long after = GC.GetAllocatedBytesForCurrentThread();
Console.WriteLine($"Collision index allocations in bytes: separate {middle-before:N0}, shared {after-middle:N0}");
if (after - middle > (middle - before) / 10)
    throw new Exception("Collision lookup is still allocating package-sized buffers.");

int meshes = 0, skeletons = 0;
foreach (var group in catalog.VertexExportsGrouped())
{
    foreach (var (pkg, export) in group.Value)
    {
        string name = export.Name, path = pkg.PackageName + "." + name;
        var a = original.GetHashFields(name, path);
        var b = shared.GetHashFields(name, path);
        if (!a.BoundMin.Equals(b.BoundMin) || !a.BoundMax.Equals(b.BoundMax)
            || !a.Origin.Equals(b.Origin) || !a.Scale.Equals(b.Scale)
            || (a.RotPitch, a.RotYaw, a.RotRoll) != (b.RotPitch, b.RotYaw, b.RotRoll)
            || original.IsSkeletal(name, path) != shared.IsSkeletal(name, path))
            throw new Exception("Bounds mismatch for " + path);
        meshes++;
        if (!original.IsSkeletal(name, path)) continue;
        var first = original.GetRefSkeleton(name, path);
        var second = shared.GetRefSkeleton(name, path);
        if (!first.Select(Bone).SequenceEqual(second.Select(Bone)))
            throw new Exception("Skeleton mismatch for " + path);
        skeletons++;
    }
}
if (skeletons == 0 || meshes <= skeletons) throw new Exception("Missing mesh coverage.");
Console.WriteLine($"PASS {meshes} meshes, including {skeletons} skeletons");

static (string, int, int) Bone(UERefBone b) => (b.Name, b.ParentIndex, b.NumChildren);
