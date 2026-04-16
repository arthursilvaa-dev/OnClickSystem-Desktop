using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using OnClickSystem.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormAdminUsuarios : Form
    {
        // Guarda a lista para a pesquisa ser rápida
        private List<object> listaCompletaUsuarios = new List<object>();

        public FormAdminUsuarios()
        {
            InitializeComponent();
        }

        private void FormAdminUsuarios_Load(object sender, EventArgs e)
        {
            CarregarUsuarios();
        }

        // ==========================================================
        // 1. CARREGAR TODOS OS USUÁRIOS
        // ==========================================================
        private void CarregarUsuarios()
        {
            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    var usuarios = db.Usuarios.OrderByDescending(u => u.DataCadastro).ToList();

                    listaCompletaUsuarios = usuarios.Select(u => new
                    {
                        ID = u.ID,
                        Nome = u.Nome,
                        Contato = $"{u.Email}\n{u.Telefone ?? "-"}", // Mostra Email e Telefone juntos
                        CPF = string.IsNullOrEmpty(u.CPF) ? "-" : u.CPF,
                        Status = u.Ativo ? "Ativo" : "Inativo",
                        Cadastro = u.DataCadastro.ToString("dd/MM/yyyy")
                    }).Cast<object>().ToList();

                    dgvUsuarios.DataSource = listaCompletaUsuarios;

                    // Ajuste de Colunas Premium
                    if (dgvUsuarios.Columns.Count > 0)
                    {
                        dgvUsuarios.Columns["ID"].Width = 50;
                        dgvUsuarios.Columns["Nome"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        dgvUsuarios.Columns["Contato"].Width = 200;
                        dgvUsuarios.Columns["Contato"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                        dgvUsuarios.Columns["CPF"].Width = 120;
                        dgvUsuarios.Columns["Status"].Width = 100;
                        dgvUsuarios.Columns["Cadastro"].Width = 100;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar usuários: " + ex.Message);
            }
        }

        // ==========================================================
        // 2. BARRA DE PESQUISA (Busca por Nome, Email ou CPF)
        // ==========================================================
        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            string busca = txtBuscar.Text.ToLower();

            if (string.IsNullOrWhiteSpace(busca))
            {
                dgvUsuarios.DataSource = listaCompletaUsuarios;
            }
            else
            {
                var filtrados = listaCompletaUsuarios.Where(u =>
                {
                    var propNome = u.GetType().GetProperty("Nome")?.GetValue(u, null)?.ToString().ToLower();
                    var propContato = u.GetType().GetProperty("Contato")?.GetValue(u, null)?.ToString().ToLower();
                    var propCpf = u.GetType().GetProperty("CPF")?.GetValue(u, null)?.ToString().ToLower();

                    return (propNome != null && propNome.Contains(busca)) ||
                           (propContato != null && propContato.Contains(busca)) ||
                           (propCpf != null && propCpf.Contains(busca));
                }).ToList();

                dgvUsuarios.DataSource = filtrados;
            }
        }

        // ==========================================================
        // 3. BOTÃO ATIVAR (Forçar Ativação)
        // ==========================================================
        private void btnAtivar_Click(object sender, EventArgs e)
        {
            AlterarStatusUsuario(true, "Você tem certeza que deseja ATIVAR este usuário manualmente?");
        }

        // ==========================================================
        // 4. BOTÃO BLOQUEAR (Inativar)
        // ==========================================================
        private void btnBloquear_Click(object sender, EventArgs e)
        {
            AlterarStatusUsuario(false, "Deseja BLOQUEAR (inativar) este usuário? Ele deixará de ter acesso aos benefícios.");
        }

        // ==========================================================
        // MOTOR DE ALTERAÇÃO NO BANCO DE DADOS
        // ==========================================================
        private void AlterarStatusUsuario(bool novoStatus, string mensagemConfirmacao)
        {
            if (dgvUsuarios.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor, clique em um usuário na tabela primeiro!", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int idUsuario = Convert.ToInt32(dgvUsuarios.SelectedRows[0].Cells["ID"].Value);
            string nomeUsuario = dgvUsuarios.SelectedRows[0].Cells["Nome"].Value.ToString();

            DialogResult confirmacao = MessageBox.Show($"{mensagemConfirmacao}\n\nUsuário: {nomeUsuario}", "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirmacao == DialogResult.Yes)
            {
                try
                {
                    var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                    optionsBuilder.UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                    using (var db = new OnClickContext(optionsBuilder.Options))
                    {
                        var usuario = db.Usuarios.Find(idUsuario);
                        if (usuario != null)
                        {
                            usuario.Ativo = novoStatus;
                            db.SaveChanges();

                            string statusTexto = novoStatus ? "ATIVADO" : "BLOQUEADO";
                            MessageBox.Show($"Usuário {statusTexto} com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            CarregarUsuarios(); // Atualiza a tabela na hora
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro ao alterar status: " + ex.Message);
                }
            }
        }

        // ==========================================================
        // PINTURA DO STATUS (Ativo = Verde / Inativo = Vermelho)
        // ==========================================================
        private void dgvUsuarios_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvUsuarios.Columns[e.ColumnIndex].Name == "Status" && e.Value != null)
            {
                string status = e.Value.ToString();
                e.CellStyle.SelectionBackColor = Color.White;

                if (status == "Ativo")
                {
                    e.CellStyle.BackColor = Color.FromArgb(220, 252, 231);
                    e.CellStyle.ForeColor = Color.FromArgb(22, 163, 74);
                    e.CellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                }
                else if (status == "Inativo")
                {
                    e.CellStyle.BackColor = Color.FromArgb(254, 226, 226);
                    e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                    e.CellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                }
            }
        }
    }
}