using BCrypt.Net;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using System;
using System.Linq;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormLogin : Form
    {
        public FormLogin()
        {
            InitializeComponent();
        }

        private void btnEntrar_Click(object sender, EventArgs e)
        {
            string emailDigitado = txtEmail.Text.Trim();
            string senhaDigitada = txtSenha.Text;

            if (string.IsNullOrEmpty(emailDigitado) || string.IsNullOrEmpty(senhaDigitada))
            {
                MessageBox.Show("Preencha o e-mail e a palavra-passe.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();

                // A LIGAÇÃO EXATA DO SEU PROJETO (Conforme o seu appsettings.json)
                optionsBuilder.UseSqlServer("Server = (localdb)\\MSSQLLocalDB; Database = OnClickSystem; Trusted_Connection = True; TrustServerCertificate = True; ");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    var utilizador = db.Usuarios.FirstOrDefault(u => u.Email == emailDigitado);

                    if (utilizador != null && BCrypt.Net.BCrypt.Verify(senhaDigitada, utilizador.Senha))
                    {
                        if (!utilizador.Ativo && utilizador.Perfil != "Admin")
                        {
                            MessageBox.Show("Conta inativa.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        // 1. GUARDA O UTILIZADOR COM SUCESSO!
                        SessaoAtual.UsuarioLogado = utilizador;

                        // 2. PREPARA O ECRÃ PRINCIPAL
                        FormPrincipal formPrincipal = new FormPrincipal();

                        // 3. O TRUQUE PARA NÃO FICAR ZUMBIS NA MEMÓRIA:
                        // Quando o ecrã principal for fechado no 'X', mata este Login também!
                        formPrincipal.FormClosed += (s, args) => this.Close();

                        // 4. ESCONDE O LOGIN E MOSTRA O SISTEMA
                        this.Hide();
                        formPrincipal.Show();
                    }
                    else
                    {
                        MessageBox.Show("E-mail ou senha incorretos.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro de servidor:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Se tiver um botão de fechar o sistema no canto da tela de login (Guna2ControlBox)
        private void btnFechar_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.Application.Exit();
        }
    }
}