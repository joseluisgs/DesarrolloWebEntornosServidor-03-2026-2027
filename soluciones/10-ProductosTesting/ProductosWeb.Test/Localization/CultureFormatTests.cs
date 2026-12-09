using System.Globalization;
using FluentAssertions;
using NUnit.Framework;

namespace ProductosWeb.Test.Localization;

/// <summary>
/// Tests de los formatos culturales del tema 22.
/// La regla es que el formato NUNCA se pide a secas: se pide a la cultura de la
/// petición. Aquí se fija la cultura a mano y se comprueba que la misma cifra se pinta
/// de dos formas distintas según el idioma, que es lo que hace la portada con
/// ToString("C"), ToString("P0"), ToString("D") y el catálogo con ToString("N2").
/// </summary>
[TestFixture]
public class CultureFormatTests
{
    [SetUp]
    public void SetUp()
    {
        _culturaAnterior = CultureInfo.CurrentCulture;
        _uiAnterior = CultureInfo.CurrentUICulture;
    }

    [TearDown]
    public void TearDown()
    {
        CultureInfo.CurrentCulture = _culturaAnterior;
        CultureInfo.CurrentUICulture = _uiAnterior;
    }

    private CultureInfo _culturaAnterior = CultureInfo.InvariantCulture;
    private CultureInfo _uiAnterior = CultureInfo.InvariantCulture;

    [TestCase("es-ES", "1.299,00")]
    [TestCase("en-US", "1,299.00")]
    public void DosDecimales_SeparaLosMilesSegunLaCultura(string cultura, string esperado)
    {
        // Arrange
        CultureInfo.CurrentCulture = new CultureInfo(cultura);
        var precio = 1299.00m;

        // Act
        var texto = precio.ToString("N2", CultureInfo.CurrentCulture);

        // Assert: el punto y la coma se cambian solos; el formato es el mismo "N2".
        texto.Should().Be(esperado);
    }

    [Test]
    public void Moneda_ElSimboloDependeDeLaCultura()
    {
        // Arrange
        var precio = 0.21m;

        // Act
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        var enEspanol = precio.ToString("C", CultureInfo.CurrentCulture);

        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        var enIngles = precio.ToString("C", CultureInfo.CurrentCulture);

        // Assert: en español la portada muestra 0,21 €; en inglés, la moneda de su región.
        enEspanol.Should().StartWith("0,21").And.EndWith("€");
        enIngles.Should().StartWith("$0.21");
    }

    [Test]
    public void Porcentaje_ElMismoValorSePintaDistinto()
    {
        // Arrange
        var iva = 0.21m;

        // Act
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        var enEspanol = iva.ToString("P0", CultureInfo.CurrentCulture);

        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        var enIngles = iva.ToString("P0", CultureInfo.CurrentCulture);

        // Assert: los dos dicen 21, pero cada cultura coloca el símbolo a su manera.
        enEspanol.Should().Contain("21");
        enIngles.Should().Be("21%");
        enEspanol.Should().NotBe(enIngles);
    }

    [Test]
    public void Fecha_FormatoLargoSegunLaCultura()
    {
        // Arrange: fecha fija para que el test no dependa del día en que se ejecute.
        var fecha = new DateTime(2026, 11, 10);

        // Act
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        var enEspanol = fecha.ToString("D", CultureInfo.CurrentCulture);

        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        var enIngles = fecha.ToString("D", CultureInfo.CurrentCulture);

        // Assert: el mismo día, dos redacciones distintas.
        enEspanol.Should().Contain("noviembre").And.Contain("2026");
        enIngles.Should().Contain("November").And.Contain("2026");
        enEspanol.Should().NotBe(enIngles);
    }
}
