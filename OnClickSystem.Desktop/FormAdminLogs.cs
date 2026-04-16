using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormAdminLogs : Form
    {
        private List<object> listaCompletaLogs = new List<object>();

        public FormAdminLogs()
        {
            InitializeComponent();
        }

        private void FormAdminLogs_Load(object sender, EventArgs e)
        {
            CarregarLogs();
        }

        // ==========================================================
        // 1. CARREGAR OS LOGS DA BASE DE DADOS
        // ==========================================================
        private void CarregarLogs()
        {
            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    // Usa 'DataHora' exatamente como está no seu LogSistema.cs
                    var logs = db.LogsSistema.OrderByDescending(l => l.DataHora).ToList();

                    // Matemática dos Cartões
                    int totalLogs = logs.Count;
                    int logsHoje = logs.Count(l => l.DataHora.Date == DateTime.Today);

                    // Como não tem coluna 'Nível', calculamos erros buscando a palavra na Ação/Detalhes
                    int totalErros = logs.Count(l =>
                        (l.Acao != null && l.Acao.ToLower().Contains("erro")) ||
                        (l.Detalhes != null && l.Detalhes.ToLower().Contains("erro")));

                    lblTotalLogs.Text = totalLogs.ToString();
                    lblLogsHoje.Text = logsHoje.ToString();
                    lblErros.Text = totalErros.ToString();

                    // Prepara a Tabela com o 'UsuarioResponsavel' em vez de Nível
                    listaCompletaLogs = logs.Select(l => new
                    {
                        Data = l.DataHora.ToString("dd/MM/yyyy HH:mm"),
                        Usuário = string.IsNullOrEmpty(l.UsuarioResponsavel) ? "Sistema" : l.UsuarioResponsavel,
                        Ação = l.Acao ?? "-",
                        Detalhes = l.Detalhes ?? "-"
                    }).Cast<object>().ToList();

                    dgvLogs.DataSource = listaCompletaLogs;

                    // Ajuste de Colunas
                    if (dgvLogs.Columns.Count > 0)
                    {
                        dgvLogs.Columns["Data"].Width = 140;
                        dgvLogs.Columns["Usuário"].Width = 120;
                        dgvLogs.Columns["Ação"].Width = 200;
                        dgvLogs.Columns["Detalhes"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; // Estica para ler tudo
                        dgvLogs.Columns["Detalhes"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar os logs: " + ex.Message);
            }
        }

        // ==========================================================
        // 2. BARRA DE PESQUISA SUPER RÁPIDA
        // ==========================================================
        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            string busca = txtBuscar.Text.ToLower();

            if (string.IsNullOrWhiteSpace(busca))
            {
                dgvLogs.DataSource = listaCompletaLogs;
            }
            else
            {
                var filtrados = listaCompletaLogs.Where(l =>
                {
                    var propUsu = l.GetType().GetProperty("Usuário")?.GetValue(l, null)?.ToString().ToLower();
                    var propAcao = l.GetType().GetProperty("Ação")?.GetValue(l, null)?.ToString().ToLower();
                    var propDetalhes = l.GetType().GetProperty("Detalhes")?.GetValue(l, null)?.ToString().ToLower();

                    return (propUsu != null && propUsu.Contains(busca)) ||
                           (propAcao != null && propAcao.Contains(busca)) ||
                           (propDetalhes != null && propDetalhes.Contains(busca));
                }).ToList();

                dgvLogs.DataSource = filtrados;
            }
        }

        // ==========================================================
        // 3. PINTURA DE CORES INTELIGENTE NA COLUNA AÇÃO
        // ==========================================================
        private void dgvLogs_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvLogs.Columns[e.ColumnIndex].Name == "Ação" && e.Value != null)
            {
                string acao = e.Value.ToString().ToLower();
                e.CellStyle.SelectionBackColor = Color.White;

                // Se a palavra "erro" ou "falha" aparecer, pinta a vermelho
                if (acao.Contains("erro") || acao.Contains("falha"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38); // Vermelho
                    e.CellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                }
                // Se for um sucesso, pinta a verde
                else if (acao.Contains("sucesso") || acao.Contains("ativado") || acao.Contains("salvo"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(22, 163, 74); // Verde
                    e.CellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                }
            }
        }
    }
}