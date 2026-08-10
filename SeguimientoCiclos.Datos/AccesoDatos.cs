using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace SeguimientoCiclos.Datos
{
    public class AccesoDatos
    {
        private readonly string cadenaConexion;

        public AccesoDatos()
        {
            ConnectionStringSettings configuracion =
                ConfigurationManager.ConnectionStrings["SeguimientoCiclos"];

            if (configuracion == null || string.IsNullOrWhiteSpace(configuracion.ConnectionString))
            {
                throw new ConfigurationErrorsException(
                    "No se encontró la cadena de conexión 'SeguimientoCiclos'.");
            }

            cadenaConexion = configuracion.ConnectionString;
        }

        public SqlConnection CrearConexion()
        {
            return new SqlConnection(cadenaConexion);
        }

        public DataTable EjecutarConsulta(string consulta, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = CrearConexion())
            using (SqlCommand comando = CrearComando(consulta, conexion, parametros))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }

        public int EjecutarAccion(string consulta, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = CrearConexion())
            using (SqlCommand comando = CrearComando(consulta, conexion, parametros))
            {
                conexion.Open();
                return comando.ExecuteNonQuery();
            }
        }

        public object EjecutarEscalar(string consulta, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = CrearConexion())
            using (SqlCommand comando = CrearComando(consulta, conexion, parametros))
            {
                conexion.Open();
                return comando.ExecuteScalar();
            }
        }

        private static SqlCommand CrearComando(
            string consulta,
            SqlConnection conexion,
            SqlParameter[] parametros)
        {
            if (string.IsNullOrWhiteSpace(consulta))
            {
                throw new ArgumentException("La consulta no puede estar vacía.", "consulta");
            }

            SqlCommand comando = new SqlCommand(consulta, conexion);
            if (parametros != null && parametros.Length > 0)
            {
                comando.Parameters.AddRange(parametros);
            }

            return comando;
        }
    }
}
