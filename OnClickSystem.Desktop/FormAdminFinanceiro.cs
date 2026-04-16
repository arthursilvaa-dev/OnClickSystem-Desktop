using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using OnClickSystem.Domain.Entities;
using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormAdminFinanceiro : Form
    {
        public FormAdminFinanceiro()
        {
            InitializeComponent();
        }

        private void FormAdminFinanceiro_Load(object sender, EventArgs e)
        {
            CarregarSaques();
        }

        // ==========================================================
        // 1. CARREGAR OS DADOS E A TABELA
        // ==========================================================
        private void CarregarSaques()
        {
            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    // Busca todos os saques e inclui os dados do Usuário que pediu
                    var saques = db.SolicitacoesSaque.Include(s => s.Usuario).ToList();

                    // Atualiza os Cartões lá em cima
                    var pendentes = saques.Where(s => s.Status == "Pendente").Sum(s => s.Valor);
                    var pagos = saques.Where(s => s.Status == "Aprovado").Sum(s => s.Valor);
                    var rejeitados = saques.Where(s => s.Status == "Rejeitado").Sum(s => s.Valor);

                    lblPendente.Text = $"R$ {pendentes:N2}";
                    lblPago.Text = $"R$ {pagos:N2}";
                    lblRejeitado.Text = $"R$ {rejeitados:N2}";

                    // Preenche a Tabela apenas com os Pendentes para o Admin trabalhar
                    var listaPendentes = saques.Where(s => s.Status == "Pendente").Select(s => new
                    {
                        ID = s.ID,
                        Usuário = s.Usuario.Nome,
                        ChavePIX = s.ChavePix ?? "Não informada",
                        Valor = $"R$ {s.Valor:N2}",
                        Data = s.DataSolicitacao.ToString("dd/MM/yyyy HH:mm"),
                        Status = s.Status
                    }).ToList();

                    dgvSaques.DataSource = listaPendentes;

                    // Ajusta colunas e esconde o ID (mas precisamos dele para os botões)
                    if (dgvSaques.Columns.Count > 0)
                    {
                        dgvSaques.Columns["ID"].Visible = false; // Esconde o ID visualmente
                        dgvSaques.Columns["Usuário"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        dgvSaques.Columns["ChavePIX"].Width = 200;
                        dgvSaques.Columns["Valor"].Width = 120;
                        dgvSaques.Columns["Data"].Width = 150;
                        dgvSaques.Columns["Status"].Width = 100;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar o financeiro: " + ex.Message);
            }
        }

        // ==========================================================
        // 2. BOTÃO APROVAR (Confirma o pagamento)
        // ==========================================================
        private void btnAprovar_Click(object sender, EventArgs e)
        {
            if (dgvSaques.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor, selecione uma linha na tabela primeiro!", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Pega o ID escondido na linha selecionada
            int idSaque = Convert.ToInt32(dgvSaques.SelectedRows[0].Cells["ID"].Value);

            DialogResult confirmacao = MessageBox.Show("Você já realizou a transferência deste valor para o usuário? Esta ação não pode ser desfeita.", "Confirmar Pagamento", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirmacao == DialogResult.Yes)
            {
                MudarStatusSaque(idSaque, "Aprovado");
            }
        }

        // ==========================================================
        // 3. BOTÃO REJEITAR (Estorna o dinheiro)
        // ==========================================================
        private void btnRejeitar_Click(object sender, EventArgs e)
        {
            if (dgvSaques.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor, selecione uma linha na tabela primeiro!", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int idSaque = Convert.ToInt32(dgvSaques.SelectedRows[0].Cells["ID"].Value);

            DialogResult confirmacao = MessageBox.Show("Deseja rejeitar este saque e DEVOLVER o saldo para a conta do usuário?", "Estornar Saque", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirmacao == DialogResult.Yes)
            {
                MudarStatusSaque(idSaque, "Rejeitado");
            }
        }

        // ==========================================================
        // MOTOR DE ATUALIZAÇÃO DO BANCO DE DADOS
        // ==========================================================
        private void MudarStatusSaque(int idSaque, string novoStatus)
        {
            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    var saque = db.SolicitacoesSaque.Find(idSaque);
                    if (saque != null)
                    {
                        saque.Status = novoStatus;

                        // Se for rejeitado, devolvemos o dinheiro criando uma transação de Crédito
                        if (novoStatus == "Rejeitado")
                        {
                            var estorno = new Transacao
                            {
                                // A CORREÇÃO ESTÁ AQUI: Usando os nomes exatos das suas tabelas!
                                ID_Usuario = saque.ID_Usuario,
                                Valor = saque.Valor,
                                Tipo = "Credito",
                                Descricao = "Estorno de Saque Rejeitado",
                                Data = DateTime.Now
                            };
                            db.Transacoes.Add(estorno);
                        }

                        db.SaveChanges();
                        MessageBox.Show($"Saque marcado como {novoStatus} com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        CarregarSaques(); // Recarrega a tabela para a linha sumir!
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao processar o saque: " + ex.Message);
            }
        }

        // ==========================================================
        // PINTURA DO STATUS NA TABELA
        // ==========================================================
        private void dgvSaques_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvSaques.Columns[e.ColumnIndex].Name == "Status" && e.Value != null)
            {
                string status = e.Value.ToString();
                e.CellStyle.SelectionBackColor = Color.White;

                if (status == "Pendente")
                {
                    e.CellStyle.BackColor = Color.FromArgb(254, 240, 138); // Fundo Amarelo
                    e.CellStyle.ForeColor = Color.FromArgb(161, 98, 7);   // Letra Laranja Escuro
                    e.CellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                }
            }
        }
    }
}