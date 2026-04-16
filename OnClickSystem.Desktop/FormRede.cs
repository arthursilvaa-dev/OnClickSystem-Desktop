using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using OnClickSystem.Domain.Entities; // Necessário para a lista de Usuários da árvore
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OnClickSystem.Desktop
{
    public partial class FormRede : Form
    {
        private List<object> listaCompletaRede = new List<object>();

        public FormRede()
        {
            InitializeComponent();
        }

        private void FormRede_Load(object sender, EventArgs e)
        {
            // Injeta as opções na caixa de níveis automaticamente se ela estiver vazia no desenho
            if (guna2ComboBox1.Items.Count == 0)
            {
                guna2ComboBox1.Items.Add("Nível 1 (Diretos)");
                guna2ComboBox1.Items.Add("Nível 2");
                guna2ComboBox1.Items.Add("Nível 3");
                guna2ComboBox1.Items.Add("Nível 4");
                guna2ComboBox1.Items.Add("Nível 5");
            }

            // Seleciona o Nível 1 por padrão quando abre a tela
            guna2ComboBox1.SelectedIndex = 0;
        }

        // ==========================================================
        // O MOTOR DE BUSCA EM CASCATA (A ÁRVORE GENEALÓGICA)
        // ==========================================================
        private void CarregarDadosRede()
        {
            if (SessaoAtual.UsuarioLogado == null) return;

            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    int meuId = SessaoAtual.UsuarioLogado.ID;

                    // 1. Descobre qual nível o usuário escolheu na caixa (Ex: Nível 2)
                    int nivelDesejado = guna2ComboBox1.SelectedIndex + 1;
                    if (nivelDesejado <= 0) nivelDesejado = 1;

                    // 2. Lógica para "mergulhar" na rede até ao nível selecionado
                    List<int?> idsPatrocinadores = new List<int?> { meuId };
                    List<Usuario> usuariosDoNivel = new List<Usuario>();

                    for (int i = 1; i <= nivelDesejado; i++)
                    {
                        // CORREÇÃO: Usando 'ID_Patrocinador' em vez de 'PatrocinadorId'
                        usuariosDoNivel = db.Usuarios.Where(u => idsPatrocinadores.Contains(u.ID_Patrocinador)).ToList();

                        // Atualiza a lista de IDs para o próximo mergulho (se houver)
                        idsPatrocinadores = usuariosDoNivel.Select(u => (int?)u.ID).ToList();

                        // Se num determinado nível não houver ninguém, paramos a busca
                        if (!idsPatrocinadores.Any()) break;
                    }

                    // 3. CARREGA OS CARTÕES (Baseado nas pessoas do nível atual)
                    int total = usuariosDoNivel.Count;
                    int ativos = usuariosDoNivel.Count(u => u.Ativo);
                    int inativos = total - ativos;

                    // O total de ganhos de rede
                    var ganhos = db.Transacoes.Where(t => t.ID_Usuario == meuId && t.Tipo.ToLower() == "credito" && t.Descricao.Contains("Rede")).Sum(t => (decimal?)t.Valor) ?? 0m;

                    lblTotalRede.Text = total.ToString();
                    lblAtivos.Text = ativos.ToString();
                    lblInativos.Text = inativos.ToString();
                    lblGanhosRede.Text = $"R$ {ganhos:N2}";

                    // 4. CARREGA A TABELA
                    listaCompletaRede = usuariosDoNivel.Select(u => new
                    {
                        Usuário = $"{u.Nome}\n{u.Email}",
                        Nível = $"Nível {nivelDesejado}", // Mostra o número dinâmico do nível!
                        Status = u.Ativo ? "Ativo" : "Inativo",
                        Cadastro = u.DataCadastro.ToString("dd/MM/yyyy")
                    }).Cast<object>().ToList();

                    dgvRede.DataSource = listaCompletaRede;

                    // Ajusta colunas
                    if (dgvRede.Columns.Count > 0)
                    {
                        dgvRede.Columns["Usuário"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        dgvRede.Columns["Usuário"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                        dgvRede.Columns["Nível"].Width = 100;
                        dgvRede.Columns["Status"].Width = 100;
                        dgvRede.Columns["Cadastro"].Width = 120;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar rede: " + ex.Message);
            }
        }

        // ==========================================================
        // EVENTO: QUANDO O USUÁRIO MUDA O NÍVEL NO COMBOBOX
        // ==========================================================
        private void guna2ComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Recarrega tudo automaticamente assim que ele troca a opção!
            CarregarDadosRede();
        }

        // ==========================================================
        // BARRA DE PESQUISA
        // ==========================================================
        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            string busca = txtBuscar.Text.ToLower();

            if (string.IsNullOrWhiteSpace(busca))
            {
                dgvRede.DataSource = listaCompletaRede;
            }
            else
            {
                var filtrados = listaCompletaRede.Where(u =>
                {
                    var propUsuario = u.GetType().GetProperty("Usuário")?.GetValue(u, null)?.ToString().ToLower();
                    return propUsuario != null && propUsuario.Contains(busca);
                }).ToList();
                dgvRede.DataSource = filtrados;
            }
        }

        // ==========================================================
        // PINTAR AS PALAVRAS ATIVO E INATIVO
        // ==========================================================
        private void dgvRede_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvRede.Columns[e.ColumnIndex].Name == "Status" && e.Value != null)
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

        // ==========================================================
        // BOTÃO DE CADASTRAR NOVO USUÁRIO NA REDE
        // ==========================================================
        private void btnCadastrar_Click(object sender, EventArgs e)
        {
            // 1. Cria a janelinha de cadastro
            FormCadastro telaCadastro = new FormCadastro();

            // 2. Abre como Pop-up (ShowDialog bloqueia o fundo!)
            var resultado = telaCadastro.ShowDialog();

            // 3. Se a janelinha for fechada com "OK" (cadastro feito), 
            // mandamos a tabela atualizar sozinha para a nova pessoa aparecer!
            if (resultado == DialogResult.OK)
            {
                CarregarDadosRede();
            }
        }
    }
}