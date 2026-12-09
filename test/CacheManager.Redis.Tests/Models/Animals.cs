using System.Text.Json.Serialization;

namespace CacheManager.Redis.Tests.Models
{
    // Base class marked for System.Text.Json polymorphism: subclasses round-trip with a "$type" note.
    [JsonDerivedType(typeof(MarkedDog), "dog")]
    [JsonDerivedType(typeof(MarkedCat), "cat")]
    public class MarkedAnimal
    {
        public string Name { get; set; } = string.Empty;
    }

    public class MarkedDog : MarkedAnimal
    {
        public string Breed { get; set; } = string.Empty;
    }

    public class MarkedCat : MarkedAnimal
    {
        public bool Indoor { get; set; }
    }

    public interface IPet
    {
        string Name { get; }
    }

    public class PetFish : IPet
    {
        public string Name { get; set; } = string.Empty;
        public bool SaltWater { get; set; }
    }

    public abstract class Shape
    {
    }

    public class Circle : Shape
    {
        public int Radius { get; set; }
    }

    // A subclass of MarkedAnimal that is not listed on it.
    public class UnlistedFish : MarkedAnimal
    {
    }

    // Writes an unlisted subclass, including a proxy of a listed one, as the base class.
    [JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToBaseType)]
    [JsonDerivedType(typeof(BaseFallbackDog), "dog")]
    public class BaseFallbackAnimal
    {
        public string Name { get; set; } = string.Empty;
    }

    public class BaseFallbackDog : BaseFallbackAnimal
    {
        public string Breed { get; set; } = string.Empty;
    }

    [JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToNearestAncestor)]
    [JsonDerivedType(typeof(AncestorFallbackDog), "dog")]
    public class AncestorFallbackAnimal
    {
    }

    public class AncestorFallbackDog : AncestorFallbackAnimal
    {
        public string Breed { get; set; } = string.Empty;
    }

    public class Kennel
    {
        public PlainAnimal? Resident { get; set; }
    }

    public class PagedList<T> : System.Collections.Generic.List<T>
    {
        public int TotalCount { get; set; }
    }

    // Listed without a name: no "$type" is written, so subclasses read back as the base class.
    [JsonDerivedType(typeof(NamelessDog))]
    public class NamelessAnimal
    {
        public string Name { get; set; } = string.Empty;
    }

    public class NamelessDog : NamelessAnimal
    {
        public string Breed { get; set; } = string.Empty;
    }

    // Base class without the attribute: subclasses read back as the base class.
    public class PlainAnimal
    {
        public string Name { get; set; } = string.Empty;
    }

    public class PlainDog : PlainAnimal
    {
        public string Breed { get; set; } = string.Empty;
    }
}
