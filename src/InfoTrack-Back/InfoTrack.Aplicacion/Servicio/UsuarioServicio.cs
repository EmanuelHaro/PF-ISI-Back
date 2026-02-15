using AutoMapper;
using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Services.Contrato;
using InfoTrack.Dominio;
using InfoTrack.Dominio.Models;
using InfoTrack.Utilities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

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

        public async Task<bool> Buscar(string nombreUsuario, string Clave)
        {
            var responseApi = new ResponseAPI<UsuarioDTO>();

            try
            {
                var usuarioDTO = await _modeloRepositorio
                    .Obtener(p => p.Username == nombreUsuario)
                    .FirstOrDefaultAsync();

                if (usuarioDTO == null)
                {
                    responseApi.Mensaje = "Usuario o contraseña incorrecta";
                    responseApi.EsCorrecto = false;
                    return false;
                }

                if (!PasswordHasher.VerifyAndMaybeUpgrade(usuarioDTO.Contraseña, Clave, out var upgradedHash))
                {
                    responseApi.Mensaje = "Usuario o contraseña incorrecta";
                    responseApi.EsCorrecto = false;
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(upgradedHash))
                {
                    // Transparent upgrade from legacy SHA256 hex to bcrypt.
                    usuarioDTO.Contraseña = upgradedHash;
                    await _modeloRepositorio.Modificar(usuarioDTO);
                }

                responseApi.Mensaje = "Usuario encontrado";
                responseApi.EsCorrecto = true;
                return true;
            }
            catch (Exception ex)
            {
                responseApi.Mensaje = ex.Message;
                responseApi.EsCorrecto = false;
                return false;
            }
        }

    }
}
