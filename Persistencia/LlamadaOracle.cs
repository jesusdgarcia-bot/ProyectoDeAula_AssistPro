using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace Persistencia
{
    public static class LlamadaOracle
    {
        internal static OracleCommand Crear(AssistProContext contexto, string funcion, OracleDbType tipoRetorno)
        {
            // El comando usa la conexión y la transacción que ya abrió el repositorio.
            var conexion = (OracleConnection)contexto.Database.Connection;
            var comando = conexion.CreateCommand();
            comando.CommandText = AssistProContext.Esquema + "." + funcion;
            comando.CommandType = CommandType.StoredProcedure;
            comando.BindByName = true;
            comando.Parameters.Add("retorno", tipoRetorno).Direction = ParameterDirection.ReturnValue;
            return comando;
        }
    }
}
