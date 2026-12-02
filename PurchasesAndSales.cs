using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows.Forms;

namespace MyProject
{
    public partial class PurchasesAndSales : Form
    {
        private string loggedInUser = "";
        private DataTable cartTable = new DataTable();

        public PurchasesAndSales(string username = "Admin")
        {
            InitializeComponent();
            loggedInUser = username;

            SetupCartTable();
            txtDiscount.TextChanged += txtDiscount_TextChanged;
            txtPaidAmount.TextChanged += txtPaidAmount_TextChanged;
        }

        private void SetupCartTable()
        {
            cartTable.Columns.Add("ID", typeof(int));
            cartTable.Columns.Add("Name", typeof(string));
            cartTable.Columns.Add("Category", typeof(string));
            cartTable.Columns.Add("Price", typeof(decimal));
            cartTable.Columns.Add("Quantity", typeof(int));
            cartTable.Columns.Add("Total", typeof(decimal));

            dataGridView1.DataSource = cartTable;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;

            ResetCalculations();
        }

        private void ResetCalculations()
        {
            txtSubTotal.Text = "0.00";
            txtDiscount.Text = "0";
            txtGrandTotal.Text = "0.00";
            txtPaidAmount.Text = "0.00";
            txtReturnAmount.Text = "0.00";
        }

        // گەڕان بە مۆبایلی کڕیار
        private void btnSearchCustomer_Click(object? sender, EventArgs e)
        {
            string phone = txtSearchPhone.Text.Trim();

            if (string.IsNullOrWhiteSpace(phone))
            {
                MessageBox.Show("تکایە ژمارەی مۆبایل بنووسە بۆ گەڕان!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSearchPhone.Focus();
                return;
            }

            try
            {
                using (SqlConnection conn = DBConnection.GetConnection())
                {
                    string query = "SELECT Name, Email, Address FROM Customers WHERE Contact = @Phone";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    adapter.SelectCommand.Parameters.AddWithValue("@Phone", phone);

                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        txtCustomerName.Text = dt.Rows[0]["Name"].ToString();
                        txtCustomerEmail.Text = dt.Rows[0]["Email"]?.ToString() ?? "";
                        txtCustomerAddress.Text = dt.Rows[0]["Address"]?.ToString() ?? "";
                    }
                    else
                    {
                        MessageBox.Show("هیچ کڕیارێک بەم ژمارە مۆبایلە نەدۆزرایەوە!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        txtCustomerName.Clear();
                        txtCustomerEmail.Clear();
                        txtCustomerAddress.Clear();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("هەڵە لە گەڕانی کڕیار: " + ex.Message, "هەڵە", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // پڕکردنەوەی خۆکارانەی Stock بەپێی نووسینی ناوی بەرهەم (بێ دەستکاریکردنی Price)
        private void txtProductName_TextChanged(object? sender, EventArgs e)
        {
            string name = txtProductName.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                txtStock.Clear();
                return;
            }

            try
            {
                using (SqlConnection conn = DBConnection.GetConnection())
                {
                    string query = "SELECT TOP 1 ProductID, Category, Quantity FROM Products WHERE ProductName LIKE @Name";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    adapter.SelectCommand.Parameters.AddWithValue("@Name", name + "%");

                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        txtProductID.Text = dt.Rows[0]["ProductID"].ToString();
                        txtCategory.Text = dt.Rows[0]["Category"].ToString();
                        txtStock.Text = dt.Rows[0]["Quantity"].ToString();
                    }
                    else
                    {
                        txtStock.Clear();
                    }
                }
            }
            catch
            {
            }
        }

        // زیادکردنی بەرهەم بۆ DataGridView دوای پشکنینی Stock
        private void btnAddToCart_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                MessageBox.Show("تکایە بەرهەمێک دیاری بکە!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!decimal.TryParse(txtPrice.Text.Trim(), out decimal price) || price <= 0)
            {
                MessageBox.Show("تکایە نرخی دروست داخڵ بکە!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPrice.Focus();
                return;
            }

            if (!int.TryParse(txtQuantity.Text.Trim(), out int qty) || qty <= 0)
            {
                MessageBox.Show("تکایە بڕی دروست (Quantity) بنووسە!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtQuantity.Focus();
                return;
            }

            int.TryParse(txtStock.Text.Trim(), out int stock);

            if (qty > stock)
            {
                MessageBox.Show($"بڕی داواکراو ({qty}) لە بڕی کۆگا ({stock}) زیاترە!", "کەمی کۆگا", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtQuantity.Focus();
                return;
            }

            int.TryParse(txtProductID.Text.Trim(), out int pid);
            decimal rowTotal = price * qty;

            cartTable.Rows.Add(pid, txtProductName.Text.Trim(), txtCategory.Text.Trim(), price, qty, rowTotal);

            CalculateTotals();

            txtProductID.Clear();
            txtProductName.Clear();
            txtCategory.Clear();
            txtStock.Clear();
            txtPrice.Clear();
            txtQuantity.Clear();
            txtProductID.Focus();
        }

        private void CalculateTotals()
        {
            decimal subTotal = 0;
            foreach (DataRow row in cartTable.Rows)
            {
                subTotal += Convert.ToDecimal(row["Total"]);
            }

            txtSubTotal.Text = subTotal.ToString("0.00");

            decimal.TryParse(txtDiscount.Text.Trim(), out decimal discountPercent);
            decimal grandTotal = subTotal - (subTotal * (discountPercent / 100));

            txtGrandTotal.Text = grandTotal.ToString("0.00");
            CalculateReturn();
        }

        private void txtDiscount_TextChanged(object? sender, EventArgs e)
        {
            CalculateTotals();
        }

        private void txtPaidAmount_TextChanged(object? sender, EventArgs e)
        {
            CalculateReturn();
        }

        private void CalculateReturn()
        {
            decimal.TryParse(txtGrandTotal.Text.Trim(), out decimal grandTotal);
            decimal.TryParse(txtPaidAmount.Text.Trim(), out decimal paid);

            decimal returnAmount = paid - grandTotal;
            txtReturnAmount.Text = returnAmount.ToString("0.00");
        }

        // خەزنکردن لە [Transaction] و Transaction_Details + کەمکردنەوەی Stock
        private void btnSaveTransaction_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCustomerName.Text))
            {
                MessageBox.Show("تکایە سەرەتا کڕیارێک دیاری بکە!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cartTable.Rows.Count == 0)
            {
                MessageBox.Show("هیچ کاڵایەک لەناو خشتەی کڕین نییە!", "ئاگاداری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal.TryParse(txtSubTotal.Text.Trim(), out decimal subTotal);
            decimal.TryParse(txtDiscount.Text.Trim(), out decimal discount);
            decimal.TryParse(txtGrandTotal.Text.Trim(), out decimal grandTotal);
            decimal.TryParse(txtPaidAmount.Text.Trim(), out decimal paid);
            decimal.TryParse(txtReturnAmount.Text.Trim(), out decimal returnAmount);

            DateTime currentDateTime = DateTime.Now;

            try
            {
                using (SqlConnection conn = DBConnection.GetConnection())
                {
                    string transQuery = @"INSERT INTO [Transaction]
                                          (Dealer_Customer_Id, SubTotal, Transaction_Date, Discount, AddedBy)
                                          VALUES
                                          (@CustId, @Total, @Date, @Discount, @AddedBy);";

                    SqlDataAdapter daTrans = new SqlDataAdapter(transQuery, conn);
                    daTrans.SelectCommand.Parameters.AddWithValue("@CustId", txtSearchPhone.Text.Trim());
                    daTrans.SelectCommand.Parameters.AddWithValue("@Total", grandTotal);
                    daTrans.SelectCommand.Parameters.AddWithValue("@Date", currentDateTime);
                    daTrans.SelectCommand.Parameters.AddWithValue("@Discount", discount);
                    daTrans.SelectCommand.Parameters.AddWithValue("@AddedBy", loggedInUser);

                    DataTable dtTrans = new DataTable();
                    daTrans.Fill(dtTrans);

                    foreach (DataRow row in cartTable.Rows)
                    {
                        int pid = Convert.ToInt32(row["ID"]);
                        decimal price = Convert.ToDecimal(row["Price"]);
                        int qty = Convert.ToInt32(row["Quantity"]);
                        decimal rowTotal = Convert.ToDecimal(row["Total"]);

                        string detailQuery = @"INSERT INTO [Transaction_Details]
                                               (Product_id, Price, Quantity, Total, Dealer_Customer_Id, Added_date, Added_By)
                                               VALUES
                                               (@PID, @Price, @Qty, @Total, @CustId, @Date, @AddedBy);

                                               UPDATE Products
                                               SET Quantity = Quantity - @Qty
                                               WHERE ProductID = @PID;";

                        SqlDataAdapter daDetail = new SqlDataAdapter(detailQuery, conn);
                        daDetail.SelectCommand.Parameters.AddWithValue("@PID", pid);
                        daDetail.SelectCommand.Parameters.AddWithValue("@Price", price);
                        daDetail.SelectCommand.Parameters.AddWithValue("@Qty", qty);
                        daDetail.SelectCommand.Parameters.AddWithValue("@Total", rowTotal);
                        daDetail.SelectCommand.Parameters.AddWithValue("@CustId", txtSearchPhone.Text.Trim());
                        daDetail.SelectCommand.Parameters.AddWithValue("@Date", currentDateTime);
                        daDetail.SelectCommand.Parameters.AddWithValue("@AddedBy", loggedInUser);

                        DataTable dtDummy = new DataTable();
                        daDetail.Fill(dtDummy);
                    }

                    MessageBox.Show("مامەڵە و وردەکارییەکان سەیڤ کران و کۆگا نوێکرایەوە!", "سەرکەوتوو", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    cartTable.Clear();
                    txtSearchPhone.Clear();
                    txtCustomerName.Clear();
                    txtCustomerEmail.Clear();
                    txtCustomerAddress.Clear();
                    txtStock.Clear();
                    ResetCalculations();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("هەڵە لە کاتی سەیڤکردندا: " + ex.Message, "هەڵە", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

    }
}