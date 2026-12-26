namespace Comgas.Domain.Products;

/// <summary>Nombre y descripción de un producto, en español y en inglés.</summary>
public sealed record ProductTexts(string Name, string NameEnglish, string Description, string DescriptionEnglish);
