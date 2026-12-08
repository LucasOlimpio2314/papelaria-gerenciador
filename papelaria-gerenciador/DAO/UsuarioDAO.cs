using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Resultado de uma tentativa de login.</summary>
    public enum ResultadoLogin
    {
        Sucesso,
        UsuarioOuSenhaInvalidos,
        UsuarioInativo
    }

    /// <summary>Acesso a dados da tabela usuarios.</summary>
    public class UsuarioDAO
    {
        /// <summary>Busca um usuário pelo login (ou null se não existir).</summary>
        public Usuario? BuscarPorLogin(string login)
        {
            const string sql = """
                SELECT id_usuario, nome, login, senha_hash, perfil, ativo, criado_em
                FROM usuarios
                WHERE login = @login
                """;

            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@login", login);

            using var r = cmd.ExecuteReader();
            if (!r.Read())
                return null;

            return new Usuario
            {
                IdUsuario = r.GetInt32("id_usuario"),
                Nome = r.GetString("nome"),
                Login = r.GetString("login"),
                SenhaHash = r.GetString("senha_hash"),
                Perfil = Enum.Parse<PerfilUsuario>(r.GetString("perfil")),
                Ativo = r.GetBoolean("ativo"),
                CriadoEm = r.GetDateTime("criado_em"),
            };
        }

        /// <summary>
        /// Valida login e senha. Em caso de sucesso, devolve o usuário em <paramref name="usuario"/>
        /// e registra o login na auditoria.
        /// </summary>
        public ResultadoLogin Autenticar(string login, string senha, out Usuario? usuario)
        {
            usuario = null;
            var encontrado = BuscarPorLogin(login.Trim());

            if (encontrado == null)
            {
                Seguranca.SimularVerificacao(senha);
                return ResultadoLogin.UsuarioOuSenhaInvalidos;
            }

            if (!Seguranca.VerificarSenha(senha, encontrado.SenhaHash, out var precisaAtualizar))
                return ResultadoLogin.UsuarioOuSenhaInvalidos;

            if (!encontrado.Ativo)
                return ResultadoLogin.UsuarioInativo;

            if (precisaAtualizar)
                AtualizarHashLegado(encontrado, senha);

            RegistrarLogin(encontrado);
            usuario = encontrado;
            return ResultadoLogin.Sucesso;
        }

        // ------------------------------------------------------------------ cadastro de usuários
        public List<Usuario> Listar(string filtro = "", bool incluirInativos = false)
        {
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand("""
                SELECT id_usuario, nome, login, senha_hash, perfil, ativo, criado_em
                FROM usuarios
                WHERE (@filtro = '' OR nome LIKE @like OR login LIKE @like)
                  AND (ativo = TRUE OR @inativos = TRUE)
                ORDER BY nome
                """, conexao);
            cmd.Parameters.AddWithValue("@filtro", filtro.Trim());
            cmd.Parameters.AddWithValue("@like", $"%{filtro.Trim()}%");
            cmd.Parameters.AddWithValue("@inativos", incluirInativos);

            var lista = new List<Usuario>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new Usuario
                {
                    IdUsuario = r.GetInt32("id_usuario"),
                    Nome = r.GetString("nome"),
                    Login = r.GetString("login"),
                    SenhaHash = r.GetString("senha_hash"),
                    Perfil = Enum.Parse<PerfilUsuario>(r.GetString("perfil")),
                    Ativo = r.GetBoolean("ativo"),
                    CriadoEm = r.GetDateTime("criado_em"),
                });
            return lista;
        }

        /// <summary>Insere ou atualiza o usuário. Senha null na alteração = mantém a senha atual.</summary>
        public int Salvar(Usuario u, string? novaSenha)
        {
            var novo = u.IdUsuario == 0;
            if (novo && string.IsNullOrEmpty(novaSenha))
                throw new InvalidOperationException("Informe a senha do novo usuário.");

            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            var sql = novo
                ? "INSERT INTO usuarios (nome, login, senha_hash, perfil) VALUES (@nome, @login, @senha, @perfil)"
                : "UPDATE usuarios SET nome = @nome, login = @login, perfil = @perfil" +
                  (novaSenha != null ? ", senha_hash = @senha" : "") + " WHERE id_usuario = @id";
            using var cmd = new MySqlCommand(sql, conexao, transacao);
            cmd.Parameters.AddWithValue("@nome", u.Nome);
            cmd.Parameters.AddWithValue("@login", u.Login);
            cmd.Parameters.AddWithValue("@perfil", u.Perfil.ToString());
            cmd.Parameters.AddWithValue("@senha", novaSenha != null ? Seguranca.HashSenha(novaSenha) : null);
            cmd.Parameters.AddWithValue("@id", u.IdUsuario);
            cmd.ExecuteNonQuery();
            if (novo) u.IdUsuario = (int)cmd.LastInsertedId;

            AuditoriaDAO.Registrar(conexao, transacao, "usuarios", novo ? "INSERT" : "UPDATE", u.IdUsuario,
                $"Usuário {(novo ? "criado" : "alterado")}: {u.Login} ({u.Perfil})" + (!novo && novaSenha != null ? " - senha redefinida" : ""));
            transacao.Commit();
            return u.IdUsuario;
        }

        public void AlterarSituacao(int idUsuario, bool ativo, string login)
        {
            if (!ativo && idUsuario == Sessao.UsuarioLogado?.IdUsuario)
                throw new InvalidOperationException("Você não pode inativar o seu próprio usuário.");

            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            using var cmd = new MySqlCommand("UPDATE usuarios SET ativo = @ativo WHERE id_usuario = @id", conexao, transacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", idUsuario);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar(conexao, transacao, "usuarios", "UPDATE", idUsuario,
                $"Usuário {(ativo ? "reativado" : "inativado")}: {login}");
            transacao.Commit();
        }

        /// <summary>
        /// Converte um hash antigo (SHA-256) para PBKDF2 no primeiro login bem-sucedido.
        /// Se a coluna ainda não tiver sido ampliada (versão 1.1.1 do banco), o login segue normalmente.
        /// </summary>
        private static void AtualizarHashLegado(Usuario usuario, string senha)
        {
            try
            {
                var novoHash = Seguranca.HashSenha(senha);
                using var conexao = Conexao.Abrir();
                using var cmd = new MySqlCommand("UPDATE usuarios SET senha_hash = @hash WHERE id_usuario = @id", conexao);
                cmd.Parameters.AddWithValue("@hash", novoHash);
                cmd.Parameters.AddWithValue("@id", usuario.IdUsuario);
                cmd.ExecuteNonQuery();
                usuario.SenhaHash = novoHash;
            }
            catch (MySqlException)
            {
                // Coluna ainda em CHAR(64): mantém o hash antigo até a migração ser aplicada.
            }
        }

        private static void RegistrarLogin(Usuario usuario)
        {
            const string sql = """
                INSERT INTO auditoria (id_usuario, tabela, operacao, id_registro, detalhes)
                VALUES (@id, 'usuarios', 'LOGIN', @id, @detalhes)
                """;

            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@id", usuario.IdUsuario);
            cmd.Parameters.AddWithValue("@detalhes", $"Login de {usuario.Login}");
            cmd.ExecuteNonQuery();
        }
    }
}
