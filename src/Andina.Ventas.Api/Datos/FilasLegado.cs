namespace Andina.Ventas.Api.Datos;

// Filas de las tablas de fa_legado: solo las columnas que usa el sistema nuevo.

public sealed class FilaCliente
{
    public int DebtorNo { get; set; }
    public string Name { get; set; } = "";
    public int SalesType { get; set; }
    public int CreditStatus { get; set; }
    public double Discount { get; set; }
    public bool Inactive { get; set; }
}

public sealed class FilaSucursal
{
    public int BranchCode { get; set; }
    public int DebtorNo { get; set; }
    public int TaxGroupId { get; set; }
    public string BranchRef { get; set; } = "";
    public bool Inactive { get; set; }
}

public sealed class FilaLista
{
    public int Id { get; set; }
    public string SalesType { get; set; } = "";
    public bool TaxIncluded { get; set; }
    public double Factor { get; set; }
}

public sealed class FilaEstadoCredito
{
    public int Id { get; set; }
    public bool DissallowInvoices { get; set; }
}

public sealed class FilaPreferencia
{
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
}

public sealed class FilaProducto
{
    public string StockId { get; set; } = "";
    public string Description { get; set; } = "";
    public int TaxTypeId { get; set; }
    public string Units { get; set; } = "";
    /// B comprado, M fabricado, D servicio, F activo fijo.
    public string MbFlag { get; set; } = "B";
    public bool NoSale { get; set; }
    public bool Inactive { get; set; }
}

public sealed class FilaPrecio
{
    public int Id { get; set; }
    public string StockId { get; set; } = "";
    public int SalesTypeId { get; set; }
    public double Price { get; set; }
}

public sealed class FilaTipoImpuesto
{
    public int Id { get; set; }
    public double Rate { get; set; }
}

public sealed class FilaGrupoImpuesto
{
    public int TaxGroupId { get; set; }
    public int TaxTypeId { get; set; }
}

public sealed class FilaTipoImpuestoProducto
{
    public int Id { get; set; }
    public bool Exempt { get; set; }
}

public sealed class FilaExencion
{
    public int ItemTaxTypeId { get; set; }
    public int TaxTypeId { get; set; }
}

public sealed class FilaFormatoNumero
{
    public int Id { get; set; }
    public int TransType { get; set; }
    public string Prefix { get; set; } = "";
    public string? Pattern { get; set; }
    public bool Default { get; set; }
    public bool Inactive { get; set; }
}

public sealed class FilaTransaccion
{
    public int TransNo { get; set; }
    public int Type { get; set; }
    public string Reference { get; set; } = "";
}

public sealed class FilaPedidoLegado
{
    public int OrderNo { get; set; }
    public int TransType { get; set; }
    public string Reference { get; set; } = "";
}

public sealed class FilaUsuario
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Password { get; set; } = "";
    public string RealName { get; set; } = "";
    public int RoleId { get; set; }
    public bool Inactive { get; set; }
}

public sealed class FilaRol
{
    public int Id { get; set; }
    public string Role { get; set; } = "";
    /// Códigos separados por «;».
    public string? Sections { get; set; }
    public string? Areas { get; set; }
    public bool Inactive { get; set; }
}
