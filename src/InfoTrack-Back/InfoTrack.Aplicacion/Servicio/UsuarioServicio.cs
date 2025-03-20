using AutoMapper;
using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Services.Contrato;
using InfoTrack.Dominio;
using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace InfoTrack.Services.Servicio
{
    public class UsuarioServicio: IUsuarioServicio
    {
        private readonly IMapper _mapper;
        private readonly ICrudRepositorio<UsuarioDTO> _modeloRepositorio;

        public UsuarioServicio(IMapper mapper, ICrudRepositorio<UsuarioDTO> modeloRepositorio)
        {
            _mapper = mapper;
            _modeloRepositorio = modeloRepositorio;
        }

        public Task<bool> Buscar(string nombreUsuario, string Clave)
        {
            var responseApi = new ResponseAPI<UsuarioDTO>();
            var usuarioDTO = new UsuarioDTO();

            try
            {
                string encryptedPassword;
                using (SHA256 sha256Hash = SHA256.Create())
                {
                    byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(Clave));
                    StringBuilder builder = new StringBuilder();
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        builder.Append(bytes[i].ToString("x2"));
                    }
                    encryptedPassword = builder.ToString();
                }

                usuarioDTO = _modeloRepositorio.Obtener(p => p.Username == nombreUsuario && p.Contraseña == encryptedPassword).FirstOrDefault();

                if (usuarioDTO == null)
                {
                    responseApi.Mensaje = "Usuario o contraseña incorrecta";
                    responseApi.EsCorrecto = false;
                    return Task.FromResult(false);
                }

                responseApi.Mensaje = "Usuario encontrado";
                responseApi.EsCorrecto = true;
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                responseApi.Mensaje = ex.Message;
                responseApi.EsCorrecto = false;
                return Task.FromResult(false);
            }
        }

    }
}
