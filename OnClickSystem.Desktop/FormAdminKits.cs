using Microsoft.EntityFrameworkCore;
using OnClickSystem.Infrastructure.Data;
using OnClickSystem.Domain.Entities;
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;

namespace OnClickSystem.Desktop
{
    public partial class FormAdminKits : Form
    {
        // Esta variável avisa o sistema se estamos a CRIAR um kit novo (0) ou a EDITAR um existente
        private int idKitSelecionado = 0;

        public FormAdminKits()
        {
            InitializeComponent();
        }

        private void FormAdminKits_Load(object sender, EventArgs e)
        {
            if (cmbStatus.Items.Count > 0) cmbStatus.SelectedIndex = 0; // Deixa "Ativo" por padrão
            CarregarKits();
        }

        // ==========================================================
        // 1. CARREGAR A TABELA DE KITS
        // ==========================================================
        private void CarregarKits()
        {
            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    var listaKits = db.Kits.Select(k => new
                    {
                        ID = k.ID,
                        Nome = k.Nome,
                        Valor = $"R$ {k.Preco:N2}", // Nota: Confirmar se a sua coluna no banco é Preco ou Valor
                        Status = k.Ativo ? "Ativo" : "Inativo"
                    }).ToList();

                    dgvKits.DataSource = listaKits;

                    if (dgvKits.Columns.Count > 0)
                    {
                        dgvKits.Columns["ID"].Width = 50;
                        dgvKits.Columns["Nome"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        dgvKits.Columns["Valor"].Width = 100;
                        dgvKits.Columns["Status"].Width = 80;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar Kits: " + ex.Message);
            }
        }

        // ==========================================================
        // 2. BOTÃO SALVAR (Cria ou Atualiza)
        // ==========================================================
        private void btnSalvar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text) || string.IsNullOrWhiteSpace(txtValor.Text))
            {
                MessageBox.Show("O Nome e o Valor são obrigatórios!", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<OnClickContext>();
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnClickSystem;Trusted_Connection=True;TrustServerCertificate=True;");

                using (var db = new OnClickContext(optionsBuilder.Options))
                {
                    // Converte o texto "150,00" para número decimal que o banco entende
                    decimal precoKit = Convert.ToDecimal(txtValor.Text.Replace("R$", "").Trim());
                    bool estaAtivo = cmbStatus.Text == "Ativo";

                    if (idKitSelecionado == 0)
                    {
                        // MODO CRIAÇÃO: Kit Novo
                        var novoKit = new Kit
                        {
                            Nome = txtNome.Text,
                            Descricao = txtDescricao.Text,
                            Preco = precoKit, // Confirme o nome da sua propriedade de preço na entidade Kit
                            Ativo = estaAtivo
                        };
                        db.Kits.Add(novoKit);
                        MessageBox.Show("Kit criado com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        // MODO EDIÇÃO: Atualizar Kit Existente
                        var kitExistente = db.Kits.Find(idKitSelecionado);
                        if (kitExistente != null)
                        {
                            kitExistente.Nome = txtNome.Text;
                            kitExistente.Descricao = txtDescricao.Text;
                            kitExistente.Preco = precoKit;
                            kitExistente.Ativo = estaAtivo;
                            MessageBox.Show("Kit atualizado com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }

                    db.SaveChanges();
                    btnLimpar_Click(null, null); // Limpa as caixas depois de salvar
                    CarregarKits(); // Atualiza a tabela
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar: Verifique se digitou o valor corretamente (Ex: 150,00). \nDetalhe: " + ex.Message);
            }
        }

        // ==========================================================
        // 3. EDITAR COM DUPLO CLIQUE NA TABELA
        // ==========================================================
        private void dgvKits_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Se o usuário clicou numa linha válida
            if (e.RowIndex >= 0)
            {
                idKitSelecionado = Convert.ToInt32(dgvKits.Rows[e.RowIndex].Cells["ID"].Value);

                // Preenche as caixas com os dados da tabela
                txtNome.Text = dgvKits.Rows[e.RowIndex].Cells["Nome"].Value.ToString();
                txtValor.Text = dgvKits.Rows[e.RowIndex].Cells["Valor"].Value.ToString().Replace("R$", "").Trim();
                cmbStatus.Text = dgvKits.Rows[e.RowIndex].Cells["Status"].Value.ToString();

                // Nota: A descrição não está na tabela visual, então pode ficar vazia ao editar pela tabela,
                // a menos que você vá buscar ao banco. Para simplificar, deixamos o usuário reescrever.
            }
        }

        // ==========================================================
        // 4. BOTÃO LIMPAR / NOVO
        // ==========================================================
        private void btnLimpar_Click(object sender, EventArgs e)
        {
            idKitSelecionado = 0; // Volta para o Modo Criação
            txtNome.Clear();
            txtValor.Clear();
            txtDescricao.Clear();
            cmbStatus.SelectedIndex = 0;
        }

        // ==========================================================
        // ESTÉTICA: PINTAR STATUS
        // ==========================================================
        private void dgvKits_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvKits.Columns[e.ColumnIndex].Name == "Status" && e.Value != null)
            {
                string status = e.Value.ToString();
                e.CellStyle.SelectionBackColor = Color.White;

                if (status == "Ativo")
                {
                    e.CellStyle.BackColor = Color.FromArgb(220, 252, 231);
                    e.CellStyle.ForeColor = Color.FromArgb(22, 163, 74);
                }
                else
                {
                    e.CellStyle.BackColor = Color.FromArgb(254, 226, 226);
                    e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                }
            }
        }
    }
}