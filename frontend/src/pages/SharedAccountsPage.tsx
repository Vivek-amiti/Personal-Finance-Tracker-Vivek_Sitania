import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { getAccounts, getAccountMembers, inviteAccountMember, updateAccountMemberRole } from "../services/accountsApi";
import type { AccountMemberRole } from "../types/models";
import { useToast } from "../hooks/useToast";

const roles: AccountMemberRole[] = ["Editor", "Viewer"];

export function SharedAccountsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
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

  const selectedAccount = (accountsQuery.data ?? []).find((item) => item.id === selectedAccountId);
  const canManageMembers = selectedAccount?.currentUserRole === "Owner";
  const inviteValidationError = !selectedAccountId
    ? "Select an account."
    : !inviteEmail.trim()
      ? "Invite email is required."
      : null;

  function submitInvite() {
    setIsInviteAttempted(true);
    if (inviteValidationError || !canManageMembers) {
      return;
    }

    inviteMutation.mutate();
  }

  return (
    <>
      <PageHeader
        title="Shared Account Management"
        subtitle="Invite family members and assign roles for collaborative finance tracking."
      />

      <article className="card" style={{ marginBottom: 16 }}>
        <div className="form-grid">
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
            <select
              value={inviteRole}
              onChange={(event) => setInviteRole(event.target.value as AccountMemberRole)}
              disabled={!canManageMembers}
            >
              {roles.map((role) => (
                <option key={role} value={role}>
                  {role}
                </option>
              ))}
            </select>
          </label>
          <div className="button-row">
            <button type="button" className="primary-btn" disabled={!canManageMembers || inviteMutation.isPending} onClick={submitInvite}>
              {inviteMutation.isPending ? "Inviting..." : "Invite Member"}
            </button>
          </div>
        </div>
        {!canManageMembers ? (
          <p className="page-subtitle">Only account owners can invite members and change roles.</p>
        ) : null}
        {isInviteAttempted && inviteValidationError ? <p className="validation-error">{inviteValidationError}</p> : null}
      </article>

      <article className="card table-wrap">
        <h3 style={{ marginTop: 0 }}>Members</h3>
        {membersQuery.isLoading ? <p className="page-subtitle">Loading members...</p> : null}
        {membersQuery.isError ? <p className="status-danger">Failed to load account members.</p> : null}
        <table className="table">
          <thead>
            <tr>
              <th>User</th>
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
                      {roles.map((role) => (
                        <option key={role} value={role}>
                          {role}
                        </option>
                      ))}
                    </select>
                  ) : (
                    member.role
                  )}
                </td>
                <td>{member.isOwner ? "Full control" : member.role === "Editor" ? "Can add/edit transactions" : "Read-only access"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </article>
    </>
  );
}
