namespace Officina.Core.Domain;

/// <summary>Broad product kind. Drives reimbursement, margin rules and the sales split.</summary>
public enum ProductKind
{
    Medicine,
    Parapharmacy,
    Device,
}

/// <summary>Therapeutic or commercial family. Labels are localised in the UI.</summary>
public enum Family
{
    AntiInfective,
    PainFever,
    Respiratory,
    Cardiovascular,
    Diabetes,
    Digestive,
    Neurology,
    Dermatology,
    Allergy,
    Musculoskeletal,
    VitaminsMinerals,
    Ophthalmology,
    Endocrine,
    Urology,
    SkinCare,
    SunCare,
    Hygiene,
    BabyCare,
    Wound,
    Monitoring,
    Injection,
}

/// <summary>Seasonal demand profile applied to daily sales.</summary>
public enum SeasonProfile
{
    Flat,
    Winter,
    Summer,
    Spring,
    Ramadan,
}

/// <summary>A sellable product (SKU). Contains no patient data by construction.</summary>
public sealed record Product
{
    public required int Id { get; init; }

    /// <summary>EAN-13 code, Algerian GS1 prefix 613. Fictional.</summary>
    public required string Barcode { get; init; }

    /// <summary>Designation as printed on the pack, e.g. "Amoxicilline 1 g, comprimés".</summary>
    public required string Name { get; init; }

    /// <summary>Pack description, e.g. "boîte de 12".</summary>
    public required string Pack { get; init; }

    /// <summary>International non-proprietary name (DCI) for medicines; null otherwise.</summary>
    public string? Dci { get; init; }

    public required ProductKind Kind { get; init; }
    public required Family Family { get; init; }
    public required SeasonProfile Season { get; init; }

    /// <summary>Public selling price (PPA) in dinars.</summary>
    public required decimal Price { get; init; }

    /// <summary>Unit purchase cost in dinars.</summary>
    public required decimal Cost { get; init; }

    /// <summary>True when the product is covered by CNAS/CASNOS third-party payment.</summary>
    public required bool Reimbursable { get; init; }

    /// <summary>Main wholesaler this product is ordered from.</summary>
    public required int PrimaryWholesalerId { get; init; }

    public decimal UnitMargin => Price - Cost;
    public decimal MarginRate => Price == 0 ? 0 : UnitMargin / Price;
}

/// <summary>A batch of a product on the shelf.</summary>
public sealed record Lot
{
    public required int Id { get; init; }
    public required int ProductId { get; init; }
    public required string BatchNumber { get; init; }
    public required DateOnly Expiry { get; init; }
    public required int Quantity { get; init; }
    public required int WholesalerId { get; init; }
    public required DateOnly ReceivedOn { get; init; }
}

/// <summary>A fictional wholesaler (grossiste répartiteur).</summary>
public sealed record Wholesaler
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string City { get; init; }

    /// <summary>Average lead time in days between order and delivery.</summary>
    public required double LeadTimeDays { get; init; }

    /// <summary>Share of ordered lines actually delivered (0..1).</summary>
    public required double FillRate { get; init; }

    /// <summary>Accepts returns of lots up to this many days before expiry. 0 = no returns.</summary>
    public required int ReturnWindowDays { get; init; }

    /// <summary>Commercial discount on medicines (0..1).</summary>
    public required double Discount { get; init; }

    /// <summary>Order cut-off hour for next delivery.</summary>
    public required int CutoffHour { get; init; }
}
