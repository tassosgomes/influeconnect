import { statusLabels } from "./admin-accounts";
import styles from "./admin-accounts.module.css";

export function AccountStatus({ status }: { status: keyof typeof statusLabels }) {
  return <span className={styles.status} data-status={status}>{statusLabels[status]}</span>;
}
