import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { PageHeader } from "../components/PageHeader";
import {
  createAccount,
  getAccountMembers,
  getAccounts,
  inviteAccountMember,
  updateAccountMemberRole,
} from "../services/accountsApi";
import { useToast } from "../hooks/useToast";
import type { AccountMemberRole, AccountType } from "../types/models";
import { formatCurrency } from "../utils/currency";

const roleOptions: AccountMemberRole[] = ["Editor", "Viewer"];

export function AccountsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [name, setName] = useState("");
  const [type, setType] = useState<AccountType>("BankAccount");
  const [openingBalance, setOpeningBalance] = useState("0");
  const [institutionName, setInstitutionName] = useState("");
  const [isCreateAttempted, setIsCreateAttempted] = useState(false);
  const [selectedAccountId, setSelectedAccountId] = useState("");
  const [inviteEmail, setInviteEmail] = useState("");
  const [inviteRole, setInviteRole] = useState<AccountMemberRole>("Viewer");
  const [isInviteAttempted, setIsInviteAttempted] = useState(false);

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  useEffect(() => {
    if (!selectedAccountId && (accountsQuery.data ?? []).length > 0) {
      setSelectedAccountId(accountsQuery.data![0].id);
    }
  }, [accountsQuery.data, selectedAccountId]);

  const membersQuery = useQuery({
    queryKey: ["account-members", selectedAccountId],
    queryFn: () => getAccountMembers(selectedAccountId),
    enabled: Boolean(selectedAccountId),
  });

  const createMutation = useMutation({
    mutationFn: createAccount,
    onSuccess: () => {
      setIsCreateAttempted(false);
      setName("");
      setOpeningBalance("0");
      setInstitutionName("");
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Account Created",
        message: "New account added successfully.",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Create Failed",
        message: "Could not create account.",
      });
    },
  });

  const inviteMutation = useMutation({
    mutationFn: () => inviteAccountMember(selectedAccountId, { email: inviteEmail.trim(), role: inviteRole }),
    onSuccess: () => {
      setIsInviteAttempted(false);
      setInviteEmail("");
      queryClient.invalidateQueries({ queryKey: ["account-members", selectedAccountId] });
      addToast({
        type: "success",
        title: "Member Invited",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Invite Failed",
      });
    },
  });

  const roleMutation = useMutation({
    mutationFn: ({ userId, role }: { userId: string; role: AccountMemberRole }) =>
      updateAccountMemberRole(selectedAccountId, userId, role),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["account-members", selectedAccountId] });
      addToast({
        type: "success",
        title: "Role Updated",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Role Update Failed",
      });
    },
  });

  const selectedAccount = (accountsQuery.data ?? []).find((account) => account.id === selectedAccountId);
  const canManageMembers = selectedAccount?.currentUserRole === "Owner";
  const validationError = !name.trim()
    ? "Account name is required."
    : Number(openingBalance) < 0
      ? "Opening balance cannot be negative."
      : null;
  const inviteValidationError = !selectedAccountId
    ? "Select an account."
    : !inviteEmail.trim()
      ? "Invite email is required."
      : null;

  function handleCreateAccount() {
    setIsCreateAttempted(true);
    if (validationError) {
      return;
    }

    createMutation.mutate({
      name,
      type,
      openingBalance: Number(openingBalance),
      institutionName,
    });
  }

  function handleInviteMember() {
    setIsInviteAttempted(true);
    if (inviteValidationError || !canManageMembers) {
      return;
    }

    inviteMutation.mutate();
  }

  return (
    <>
      <PageHeader title="Accounts" subtitle="Track balances and manage who can collaborate on each account." />
      <article className="card" style={{ marginBottom: 16 }}>
        <h3 style={{ marginTop: 0 }}>Create Account</h3>
        <div className="form-grid">
          <label className="field">
            <span>Account Name</span>
            <input value={name} onChange={(event) => setName(event.target.value)} placeholder="Primary Bank" />
          </label>
          <label className="field">
            <span>Type</span>
            <select value={type} onChange={(event) => setType(event.target.value as AccountType)}>
              <option value="BankAccount">Bank Account</option>
              <option value="CreditCard">Credit Card</option>
              <option value="CashWallet">Cash Wallet</option>
              <option value="SavingsAccount">Savings Account</option>
            </select>
          </label>
          <label className="field">
            <span>Opening Balance</span>
            <input
              type="number"
              min="0"
              step="0.01"
              value={openingBalance}
              onChange={(event) => setOpeningBalance(event.target.value)}
              placeholder="0.00"
            />
          </label>
          <label className="field">
            <span>Institution</span>
            <input value={institutionName} onChange={(event) => setInstitutionName(event.target.value)} placeholder="HDFC / SBI / Cash" />
          </label>
          <div className="button-row">
            <button
              type="button"
              className="primary-btn"
              onClick={handleCreateAccount}
              disabled={createMutation.isPending}
            >
              {createMutation.isPending ? "Creating..." : "Create Account"}
            </button>
          </div>
        </div>
        {isCreateAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      {accountsQuery.isLoading ? <p className="page-subtitle">Loading accounts...</p> : null}
      {accountsQuery.isError ? <p className="status-danger">Failed to load accounts.</p> : null}

      <section className="stats-grid">
        {(accountsQuery.data ?? []).map((account) => (
          <article className="card" key={account.id}>
            <div className="stat-label">
              {account.name} ({account.type})
            </div>
            <h3 className={`stat-value ${account.currentBalance < 0 ? "status-danger" : "status-success"}`}>
              {formatCurrency(account.currentBalance)}
            </h3>
            <p className="page-subtitle">Role: {account.currentUserRole ?? "Viewer"}</p>
            {account.institutionName ? <p className="page-subtitle">{account.institutionName}</p> : null}
          </article>
        ))}
      </section>

      <article className="card" style={{ marginTop: 16 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8, flexWrap: "wrap" }}>
          <h3 style={{ margin: 0 }}>Shared With</h3>
          <Link className="page-subtitle" to="/shared-accounts">
            Open dedicated shared account manager
          </Link>
        </div>

        <div className="form-grid" style={{ marginTop: 12 }}>
          <label className="field">
            <span>Account</span>
            <select value={selectedAccountId} onChange={(event) => setSelectedAccountId(event.target.value)}>
              {(accountsQuery.data ?? []).map((account) => (
                <option key={account.id} value={account.id}>
                  {account.name} ({account.currentUserRole})
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Invite Email</span>
            <input
              type="email"
              value={inviteEmail}
              onChange={(event) => setInviteEmail(event.target.value)}
              placeholder="family.member@example.com"
              disabled={!canManageMembers}
            />
          </label>
          <label className="field">
            <span>Role</span>
            <select value={inviteRole} onChange={(event) => setInviteRole(event.target.value as AccountMemberRole)} disabled={!canManageMembers}>
              {roleOptions.map((role) => (
                <option key={role} value={role}>
                  {role}
                </option>
              ))}
            </select>
          </label>
          <div className="button-row">
            <button type="button" className="primary-btn" disabled={!canManageMembers || inviteMutation.isPending} onClick={handleInviteMember}>
              {inviteMutation.isPending ? "Inviting..." : "Invite"}
            </button>
          </div>
        </div>

        {!canManageMembers ? <p className="page-subtitle">Only owners can invite members and edit roles.</p> : null}
        {isInviteAttempted && inviteValidationError ? <p className="validation-error">{inviteValidationError}</p> : null}

        <div className="table-wrap" style={{ marginTop: 12 }}>
          <table className="table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Role</th>
                <th>Access</th>
              </tr>
            </thead>
            <tbody>
              {(membersQuery.data ?? []).map((member) => (
                <tr key={member.userId}>
                  <td>{member.displayName || "User"}</td>
                  <td>{member.email}</td>
                  <td>
                    {member.isOwner ? (
                      "Owner"
                    ) : canManageMembers ? (
                      <select
                        value={member.role}
                        onChange={(event) =>
                          roleMutation.mutate({
                            userId: member.userId,
                            role: event.target.value as AccountMemberRole,
                          })
                        }
                      >
                        {roleOptions.map((role) => (
                          <option key={role} value={role}>
                            {role}
                          </option>
                        ))}
                      </select>
                    ) : (
                      member.role
                    )}
                  </td>
                  <td>{member.isOwner ? "Full control" : member.role === "Editor" ? "Can add/edit" : "Read-only"}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </article>
    </>
  );
}
