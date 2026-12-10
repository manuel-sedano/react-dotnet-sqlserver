import { Alert } from '@mui/material';
import { useContext, type ReactNode } from 'react';
import { UserContext } from '~/contexts/userContext';

/** UI guard only. The backend must authorize every operation independently. */
export default function ProtectedRoute({ permission, children }: { permission: string; children: ReactNode }) {
  const user = useContext(UserContext)?.user;
  if (!user?.hasPermission(permission)) return <Alert severity="warning">No tiene permisos para consultar esta sección (403).</Alert>;
  return children;
}
