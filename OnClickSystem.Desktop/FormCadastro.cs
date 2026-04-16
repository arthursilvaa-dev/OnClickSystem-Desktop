using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using OnClickSystem.Domain.Entities;
using System;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormCadastro : Form
    {
        public FormCadastro()
        {
            InitializeComponent();
        }

        // ==========================================================
        // BOTÃO SALVAR (Guarda no Banco de Dados)
        // ==========================================================
        private void btnSalvar_Click(object sender, EventArgs e)
        {
            // 1. Validação simples para ninguém cadastrar vazio
            if (string.IsNullOrWhiteSpace(txtNome.Text) || string.IsNullOrWhiteSpace(txtEmail.Text) || string.IsNullOrWhiteSpace(txtSenha.Text))
            {
                MessageBox.Show("Por favor, preencha pelo menos o Nome, E-mail e Senha!", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                // ATENÇÃO: Confirme se esta é a string de conexão que usou na Rede!
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    // 2. Prepara o Novo Usuário com os dados da tela
                    var novoUsuario = new Usuario
                    {
                        Nome = txtNome.Text.Trim(),
                        Email = txtEmail.Text.Trim(),
                        Telefone = txtTelefone.Text.Trim(),
                        CPF = txtCpf.Text.Trim(),

                        // NOTA: Em produção idealmente usaríamos um Hash para a senha. 
                        // Como estamos no Desktop, guardamos a string digitada.
                        Senha = txtSenha.Text,

                        // O "Pulo do Gato": O Patrocinador desta pessoa é o Usuário que está logado agora!
                        ID_Patrocinador = SessaoAtual.UsuarioLogado.ID,

                        Ativo = false, // Começa inativo até pagar o Kit na Loja
                        DataCadastro = DateTime.Now,
                        Perfil = "Usuario" // Perfil padrão
                    };

                    // 3. Salva no banco de dados
                    db.Usuarios.Add(novoUsuario);
                    db.SaveChanges();

                    MessageBox.Show("Novo indicado cadastrado com sucesso na sua rede!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Fecha a janelinha (Voltando para a tela de Rede automaticamente)
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar cadastro: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==========================================================
        // BOTÃO CANCELAR (Fecha a tela sem fazer nada)
        // ==========================================================
        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}