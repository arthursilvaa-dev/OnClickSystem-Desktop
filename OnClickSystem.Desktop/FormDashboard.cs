using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using System;
using System.Linq;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormDashboard : Form
    {
        public FormDashboard()
        {
            InitializeComponent();
        }

        private void FormDashboard_Load(object sender, EventArgs e)
        {
            CarregarResumoFinanceiro();
        }

        private void CarregarResumoFinanceiro()
        {
            // BARREIRA DE SEGURANÇA CONTRA ERROS DE TELA VAZIA
            if (SessaoAtual.UsuarioLogado == null) return;

            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    int meuId = SessaoAtual.UsuarioLogado.ID;

                    // ============================================
                    // 1, 2 e 3: CÁLCULO DOS CARDS SUPERIORES
                    // ============================================
                    var entradas = db.Transacoes
                                     .Where(t => t.ID_Usuario == meuId && t.Tipo.ToLower() == "credito")
                                     .Sum(t => (decimal?)t.Valor) ?? 0m;

                    var saidas = db.Transacoes
                                   .Where(t => t.ID_Usuario == meuId && t.Tipo.ToLower() == "debito")
                                   .Sum(t => (decimal?)t.Valor) ?? 0m;

                    decimal saldoAtual = entradas - saidas;

                    lblSaldo.Text = $"R$ {saldoAtual:N2}";
                    lblGanhos.Text = $"R$ {entradas:N2}";

                    int meusDiretos = db.Usuarios.Count(u => u.ID_Patrocinador == meuId);
                    lblDiretos.Text = meusDiretos.ToString();

                    // ============================================
                    // 4. CARREGA O EXTRATO NA TABELA
                    // ============================================
                    var extrato = db.Transacoes
                        .Where(t => t.ID_Usuario == meuId)
                        // AQUI: Trocámos DataTransacao por Data
                        .OrderByDescending(t => t.Data)
                        .Take(50)
                        .Select(t => new
                        {
                            // AQUI: Trocámos DataTransacao por Data
                            Data = t.Data.ToString("dd/MM/yyyy HH:mm"),
                            Descricao = t.Descricao,
                            Valor = t.Tipo.ToLower() == "credito" ? $"+ R$ {t.Valor:N2}" : $"- R$ {t.Valor:N2}",
                            Tipo = t.Tipo
                        })
                        .ToList();

                    dgvExtrato.DataSource = extrato;

                    // Ajusta a largura das colunas para a tabela ficar bonita
                    if (dgvExtrato.Columns.Count > 0)
                    {
                        dgvExtrato.Columns["Data"].Width = 120;
                        dgvExtrato.Columns["Valor"].Width = 100;
                        dgvExtrato.Columns["Descricao"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar o dashboard:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Este evento foi criado porque provavelmente você deu um duplo clique sem querer numa Label no ecrã de Desenho. Pode deixá-lo aqui vazio sem problemas!
        private void guna2HtmlLabel2_Click(object sender, EventArgs e)
        {
        }
    }
}