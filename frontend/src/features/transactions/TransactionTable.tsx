import type { FinanceTransaction } from "../../types/models";
import { formatCurrency } from "../../utils/currency";

type TransactionTableProps = {
  rows: FinanceTransaction[];
  onEdit: (row: FinanceTransaction) => void;
  onDelete: (id: string) => void;
  isDeleting: boolean;
};

export function TransactionTable({ rows, onEdit, onDelete, isDeleting }: TransactionTableProps) {
  return (
    <div className="card table-wrap">
      <table className="table">
        <thead>
          <tr>
            <th>Date</th>
            <th>Merchant</th>
            <th>Category</th>
            <th>Account</th>
            <th>Type</th>
            <th>Amount</th>
            <th>Action</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => {
            const signedAmount = row.type === "Expense" ? -row.amount : row.amount;
            const accountLabel =
              row.type === "Transfer"
                ? `${row.accountName ?? "-"} -> ${row.destinationAccountName ?? "-"}`
                : row.accountName ?? "-";
            return (
              <tr key={row.id}>
                <td>{row.date}</td>
                <td>{row.merchant ?? row.note ?? "Transaction"}</td>
                <td>{row.categoryName ?? "-"}</td>
                <td>{accountLabel}</td>
                <td>{row.type}</td>
                <td className={row.type === "Expense" ? "status-danger" : "status-success"}>
                  {formatCurrency(signedAmount)}
                </td>
                <td>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ backgroundColor: "#1c5a9e", padding: "6px 10px", marginRight: 6 }}
                    onClick={() => {
                      onEdit(row);
                    }}
                  >
                    Edit
                  </button>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ backgroundColor: "#8b2d25", padding: "6px 10px" }}
                    onClick={() => {
                      onDelete(row.id);
                    }}
                    disabled={isDeleting}
                  >
                    Delete
                  </button>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
