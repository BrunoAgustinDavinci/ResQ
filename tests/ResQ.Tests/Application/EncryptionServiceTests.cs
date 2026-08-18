using ResQ.Application.Services;

namespace ResQ.Tests.Application;

public class EncryptionServiceTests
{
    private readonly EncryptionService _sut = new("clave-de-prueba-para-los-tests-32b");

    [Theory]
    [InlineData("45123678")]
    [InlineData("Martín Ñandú Verificación")]
    [InlineData("Avenida Presidente Perón 1234")]
    [InlineData("a")]
    public void Encrypt_seguido_de_Decrypt_devuelve_el_valor_original(string original)
    {
        var encriptado = _sut.Encrypt(original);
        var desencriptado = _sut.Decrypt(encriptado);

        Assert.Equal(original, desencriptado);
    }

    [Fact]
    public void Encrypt_de_null_devuelve_null()
    {
        Assert.Null(_sut.Encrypt(null));
    }

    [Fact]
    public void Encrypt_de_string_vacio_devuelve_string_vacio()
    {
        Assert.Equal(string.Empty, _sut.Encrypt(string.Empty));
    }

    [Fact]
    public void Decrypt_de_null_devuelve_null()
    {
        Assert.Null(_sut.Decrypt(null));
    }

    [Fact]
    public void Encrypt_antepone_el_prefijo_ENC()
    {
        var encriptado = _sut.Encrypt("dato sensible");

        Assert.StartsWith("ENC:", encriptado);
    }

    [Fact]
    public void Encrypt_es_idempotente_no_reencripta_un_valor_ya_encriptado()
    {
        var encriptadoUnaVez = _sut.Encrypt("dato sensible")!;
        var encriptadoDeNuevo = _sut.Encrypt(encriptadoUnaVez);

        Assert.Equal(encriptadoUnaVez, encriptadoDeNuevo);
    }

    [Fact]
    public void Encrypt_de_un_mismo_valor_dos_veces_produce_salidas_distintas()
    {
        // AES-CBC genera un IV aleatorio en cada llamada. Si dos encriptaciones
        // del mismo valor dieran el mismo resultado, un atacante podria detectar
        // valores repetidos sin desencriptar nada (falla de seguridad semantica).
        var primera = _sut.Encrypt("mismo valor");
        var segunda = _sut.Encrypt("mismo valor");

        Assert.NotEqual(primera, segunda);
    }

    [Fact]
    public void Decrypt_de_un_valor_legado_sin_prefijo_ENC_lo_devuelve_sin_cambios()
    {
        // Los datos semilla de Inserts.sql quedaron en texto plano (ver CRIT-01).
        // Decrypt() debe mostrarlos tal cual, no intentar desencriptarlos.
        var legado = "1704";

        Assert.Equal(legado, _sut.Decrypt(legado));
    }

    [Fact]
    public void Decrypt_con_una_clave_distinta_a_la_que_encripto_no_revienta()
    {
        // Simula el escenario de CRIT-03: datos cifrados con una clave rotada.
        // Decrypt no debe tirar excepcion, debe degradar devolviendo el valor
        // tal cual llego (mismo criterio que el catch de la implementacion).
        var otraInstancia = new EncryptionService("otra-clave-completamente-distinta");
        var encriptadoConOtraClave = otraInstancia.Encrypt("dato")!;

        var resultado = _sut.Decrypt(encriptadoConOtraClave);

        Assert.Equal(encriptadoConOtraClave, resultado);
    }

    [Theory]
    [InlineData("45123678")]                          // DNI corto: caso que desbordaba nvarchar(20) en CRIT-01
    [InlineData("+54 9 11 5555-4444")]                 // Telefono largo: desbordaba nvarchar(20)
    [InlineData("Avenida Presidente Perón 1234, CABA")] // Texto con acentos: bytes UTF-8 > caracteres
    public void El_largo_de_salida_de_Encrypt_es_predecible_y_no_depende_de_un_limite_fijo(string valor)
    {
        // Este es el test que habria detectado CRIT-01 antes de llegar al repo:
        // el ciphertext en Base64 de AES-256-CBC crece en bloques de 16 bytes,
        // asi que su largo nunca es igual al del texto plano. Documentarlo aca
        // dej constancia de por que las columnas de Formulario son nvarchar(max)
        // y no un numero fijo (ver CreateResQ.sql y FormularioConfiguration.cs).
        var encriptado = _sut.Encrypt(valor)!;

        var plainBytes = System.Text.Encoding.UTF8.GetByteCount(valor);
        var bloquesCifrado = ((plainBytes / 16) + 1) * 16; // PKCS7: siempre agrega al menos 1 bloque
        var combinado = 16 /* IV */ + bloquesCifrado;
        var base64EsperadoMax = 4 * ((combinado + 2) / 3); // cota superior de Base64
        var largoEsperadoMax = "ENC:".Length + base64EsperadoMax;

        Assert.True(
            encriptado.Length <= largoEsperadoMax,
            $"'{valor}' produjo {encriptado.Length} caracteres, se esperaba como maximo {largoEsperadoMax}");
    }
}
