import { useContext, useEffect, useState, type FormEvent } from 'react';
import { Alert, Box, Button, CircularProgress, Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TablePagination, TextField, Typography } from '@mui/material';
import { useSnackbar } from 'notistack';
import { UserContext } from '~/contexts/userContext';
import ProtectedRoute from '~/components/protectedRoute';
import { apiRequest, type PaginatedResponse } from '~/services/apiClient';

interface Registro {
  idRegistro: number;
  nombre: string;
  descripcion?: string | null;
  fechaAlta: string;
}

const endpoint = 'v1/registros';

export default function Registros() {
  return <ProtectedRoute permission="registros.read"><RegistrosPage /></ProtectedRoute>;
}

function RegistrosPage() {
  const user = useContext(UserContext)?.user;
  const canWrite = user?.hasPermission('registros.write') ?? false;
  const [items, setItems] = useState<Registro[]>([]);
  const [page, setPage] = useState(0);
  const [limit, setLimit] = useState(10);
  const [total, setTotal] = useState(0);
  const [nombre, setNombre] = useState('');
  const [descripcion, setDescripcion] = useState('');
  const [editing, setEditing] = useState<number | null>(null);
  const [busy, setBusy] = useState(true);
  const [error, setError] = useState('');
  const { enqueueSnackbar } = useSnackbar();

  async function load(targetPage = page, targetLimit = limit, signal?: AbortSignal) {
    const result = await apiRequest<PaginatedResponse<Registro>>(`${endpoint}?page=${targetPage + 1}&limit=${targetLimit}`, { signal });
    if (signal?.aborted) return;
    setItems(result.data);
    setTotal(result.meta.total);
    if (targetPage > 0 && result.data.length === 0) setPage(Math.max(0, Math.ceil(result.meta.total / targetLimit) - 1));
  }
  async function refresh(signal?: AbortSignal) {
    setBusy(true); setError('');
    try { await load(page, limit, signal); }
    catch (e) { if (!signal?.aborted) setError(e instanceof Error ? e.message : 'Error inesperado.'); }
    finally { if (!signal?.aborted) setBusy(false); }
  }
  useEffect(() => {
    const controller = new AbortController();
    void refresh(controller.signal);
    return () => controller.abort();
  }, [page, limit]);

  function reset() { setEditing(null); setNombre(''); setDescripcion(''); }
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setBusy(true); setError('');
    try {
      await apiRequest<unknown>(editing === null ? endpoint : `${endpoint}/${editing}`, { method: editing === null ? 'POST' : 'PUT', body: { nombre: nombre.trim(), descripcion: descripcion.trim() || null } });
      enqueueSnackbar(editing === null ? 'Registro guardado en SQL Server.' : 'Registro actualizado.', { variant: 'success' });
      const wasCreating = editing === null;
      reset();
      if (wasCreating && page !== 0) setPage(0); else await load();
    } catch (e) { setError(e instanceof Error ? e.message : 'Error inesperado.'); }
    finally { setBusy(false); }
  }
  async function remove(id: number) {
    if (!window.confirm('¿Eliminar este registro de demostración?')) return;
    setBusy(true); setError('');
    try { await apiRequest<void>(`${endpoint}/${id}`, { method: 'DELETE' }); enqueueSnackbar('Registro eliminado.', { variant: 'success' }); await load(); }
    catch (e) { setError(e instanceof Error ? e.message : 'Error inesperado.'); }
    finally { setBusy(false); }
  }
  return (
    <Stack spacing={2}>
      <Typography variant="h5" component="h1">Registros de demostración</Typography>
      <Typography color="text.secondary">Ejemplo técnico de autenticación y persistencia: React → BFF → API → SQL Server.</Typography>
      {error && <Alert severity="error">{error}</Alert>}
      {!canWrite && <Alert severity="info">El usuario actual no tiene el rol de escritura. La API valida los permisos de cada solicitud.</Alert>}
      {canWrite && <Paper variant="outlined" sx={{ p: 2 }}>
        <Box component="form" onSubmit={save}>
          <Stack spacing={2}>
            <Typography variant="h6">{editing === null ? 'Nuevo registro' : 'Editar registro'}</Typography>
            <TextField label="Nombre" value={nombre} onChange={e => setNombre(e.target.value)} required slotProps={{ htmlInput: { maxLength: 200 } }} />
            <TextField label="Descripción" value={descripcion} onChange={e => setDescripcion(e.target.value)} multiline slotProps={{ htmlInput: { maxLength: 1000 } }} />
            <Stack direction="row" spacing={1}><Button type="submit" variant="contained" disabled={busy || !nombre.trim()}>Guardar</Button>{editing !== null && <Button onClick={reset}>Cancelar</Button>}</Stack>
          </Stack>
        </Box>
      </Paper>}
      <Box><Button variant="outlined" onClick={() => void refresh()} disabled={busy}>Actualizar listado</Button> {busy && <CircularProgress size={20} />}</Box>
      <TableContainer component={Paper} variant="outlined">
        <Table size="small">
          <TableHead><TableRow><TableCell>ID</TableCell><TableCell>Nombre</TableCell><TableCell>Descripción</TableCell><TableCell>Fecha de alta</TableCell>{canWrite && <TableCell>Acciones</TableCell>}</TableRow></TableHead>
          <TableBody>
            {items.map(item => <TableRow key={item.idRegistro}>
              <TableCell>{item.idRegistro}</TableCell><TableCell>{item.nombre}</TableCell><TableCell>{item.descripcion ?? '—'}</TableCell><TableCell>{new Date(item.fechaAlta).toLocaleString()}</TableCell>
              {canWrite && <TableCell><Button size="small" onClick={() => { setEditing(item.idRegistro); setNombre(item.nombre); setDescripcion(item.descripcion ?? ''); }} disabled={busy}>Editar</Button><Button size="small" color="error" onClick={() => void remove(item.idRegistro)} disabled={busy}>Eliminar</Button></TableCell>}
            </TableRow>)}
            {!busy && items.length === 0 && <TableRow><TableCell colSpan={canWrite ? 5 : 4}>No hay registros.</TableCell></TableRow>}
          </TableBody>
        </Table>
        <TablePagination component="div" count={total} page={Math.min(page, Math.max(0, Math.ceil(total / limit) - 1))} rowsPerPage={limit}
          rowsPerPageOptions={[10, 25, 50, 100]} labelRowsPerPage="Registros por página"
          onPageChange={(_, next) => { if (!busy) { reset(); setPage(next); } }}
          onRowsPerPageChange={event => { if (!busy) { reset(); setPage(0); setLimit(Number(event.target.value)); } }} />
      </TableContainer>
    </Stack>
  );
}
