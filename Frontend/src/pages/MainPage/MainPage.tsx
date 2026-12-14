import { useMemo, useState } from 'react';
import { useLoaderData, useRevalidator, useNavigation } from 'react-router-dom';
import { appointmentApi } from '../../api/axios';
import { rebookAppointmentGrpc } from '../../api/appointmentGrpc';
import { RpcError } from '@protobuf-ts/runtime-rpc';
import { AppointmentsHeader } from '../../components/Appointments/AppointmentsHeader';
import { AppointmentsList } from '../../components/Appointments/AppointmentsList';
import { CreateAppointmentTab } from '../../components/Appointments/CreateAppointmentTab';
import { Layout } from '../../Layouts/Layout';
import { useUserStore } from '../../store/useUser';
import type { Appointment } from '../../types/appointment';
import { AppointmentStatus } from '../../types/enums/appointmentStatus';
import { normalizeAppointments } from '../../utils/appointmentUtils';
import toast from 'react-hot-toast';
import axios, { AxiosError } from 'axios';

export const mainPageLoader = async (): Promise<Appointment[]> => {
  const response = await appointmentApi.get<Appointment[]>('');
  return response.data;
};

export const MainPage = () => {
  const user = useUserStore((state) => state.user);
  const hasRole = useUserStore((state) => state.hasRole);

  const appointments = useLoaderData() as Appointment[];
  const revalidator = useRevalidator();
  const navigation = useNavigation();

  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [editingAppointment, setEditingAppointment] = useState<Appointment | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const isRevalidating =
    revalidator.state === 'loading' || navigation.state === 'loading';

  const isDoctor = hasRole('Doctor');
  const isAdmin = hasRole('Admin');
  const canCreate = hasRole(['Patient', 'Admin']);

  const normalizedAppointments = useMemo(
    () => normalizeAppointments(appointments),
    [appointments]
  );

  const upcomingCount = useMemo(
    () =>
      normalizedAppointments.filter(
        (app) => app.status === AppointmentStatus.Upcoming
      ).length,
    [normalizedAppointments]
  );

  const handleOpenCreate = () => {
    setEditingAppointment(null);
    setIsCreateOpen(true);
  };

  const handleOpenEdit = (appointment: Appointment) => {
    setEditingAppointment(appointment);
    setIsCreateOpen(true);
  };

  const handleCloseModal = () => {
    setIsCreateOpen(false);
    setEditingAppointment(null);
  };

  const handleSaveAppointment = async (newAppointment: Omit<Appointment, 'id'>) => {
    setActionError(null);
    try {
      await appointmentApi.post('', newAppointment);
      toast.success('Appointment created successfully');
      revalidator.revalidate();
    } catch (error: unknown) {
      const axiosError = axios.isAxiosError<{ message?: string }>(error)
        ? (error as AxiosError<{ message?: string }>)
        : null;

      console.error('Failed to create appointment:', axiosError?.response?.data ?? error);

      if (axiosError?.response?.status !== 409) {
        setActionError(
          axiosError?.response?.data?.message || 'Failed to create appointment.'
        );
      }

      throw error;
    }
  };

  const handleRebookAppointment = async (
    oldAppointmentId: string,
    updatedAppointment: Omit<Appointment, 'id'>
  ) => {
    setActionError(null);
    try {
      await rebookAppointmentGrpc(oldAppointmentId, updatedAppointment);
      toast.success('Appointment re-booked successfully');
      revalidator.revalidate();
    } catch (error: unknown) {
      console.error('Failed to re-book appointment via gRPC:', error);

      if (error instanceof RpcError) {
        if (error.code !== 'FAILED_PRECONDITION' && error.code !== 'ALREADY_EXISTS') {
          setActionError(error.message || 'Failed to re-book appointment.');
        }
      } else {
        setActionError('Failed to re-book appointment.');
      }

      throw error;
    }
  };

  const handleDeleteAppointment = async (appointmentId: string) => {
    setActionError(null);
    try {
      await appointmentApi.delete(`/${appointmentId}`);
      toast.success('Appointment deleted successfully');
      revalidator.revalidate();
    } catch (error: unknown) {
      const axiosError = axios.isAxiosError<{ message?: string }>(error)
        ? (error as AxiosError<{ message?: string }>)
        : null;

      console.error('Failed to delete appointment:', axiosError?.response?.data ?? error);

      const message =
        axiosError?.response?.data?.message || 'Failed to delete appointment.';
      setActionError(message);
      toast.error(message);

      throw error;
    }
  };

  const pageTitle = isAdmin
    ? 'Administration Dashboard'
    : isDoctor
      ? 'Doctor Schedule'
      : 'Dashboard';

  const sectionTitle = isAdmin
    ? 'All Clinic Appointments'
    : isDoctor
      ? 'My Consultations'
      : 'My Appointments';

  return (
    <Layout user={user}>
      <h1 className="text-2xl font-bold text-slate-900">{pageTitle}</h1>

      <div className="mt-4.5 bg-white rounded-xl border border-slate-200 shadow-sm p-6">
        <AppointmentsHeader
          title={sectionTitle}
          countLabel={isDoctor ? 'Upcoming Patients' : 'Upcoming Visits'}
          upcomingCount={upcomingCount}
          canCreate={canCreate}
          onOpenCreate={handleOpenCreate}
        />

        {actionError && (
          <div className="mt-4 py-3 px-4 text-center text-red-600 bg-red-50 rounded-lg text-sm border border-red-200">
            {actionError}
          </div>
        )}

        <div className="mt-6">
          <AppointmentsList
            appointments={normalizedAppointments}
            isLoading={isRevalidating}
            emptyMessage={
              isDoctor
                ? 'No consultations scheduled for your patients.'
                : 'No appointments scheduled.'
            }
            onDeleteAppointment={handleDeleteAppointment}
            onEditAppointment={handleOpenEdit}
          />
        </div>
      </div>

      <CreateAppointmentTab
        isOpen={isCreateOpen}
        onClose={handleCloseModal}
        onSave={handleSaveAppointment}
        editingAppointment={editingAppointment}
        onRebook={handleRebookAppointment}
      />
    </Layout>
  );
};