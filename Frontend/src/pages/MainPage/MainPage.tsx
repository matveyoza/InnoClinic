import { useState } from 'react';
import { useLoaderData, useRevalidator, useNavigation } from 'react-router-dom';
import { appointmentApi } from '../../api/axios';
import { AppointmentCard } from '../../components/Appointments/AppointmentCard';
import { CreateAppointmentTab } from '../../components/Appointments/CreateAppointmentTab';
import { Layout } from '../../Layouts/Layout';
import { useUserStore } from '../../store/useUser';
import type { Appointment } from '../../types/appointment';
import { AppointmentStatus } from '../../types/enums/appointmentStatus';
import toast from 'react-hot-toast';

export const mainPageLoader = async (): Promise<Appointment[]> => {
  const response = await appointmentApi.get<Appointment[]>('');
  return response.data;
};

const isPastAppointment = (app: Appointment): boolean => {
  if (!app.date) return false;
  const dateOnly = app.date.split('T')[0];
  const rawTime = app.time || '23:59:59';
  const normalizedTime = rawTime.length === 5 ? `${rawTime}:00` : rawTime;

  const appointmentDateTime = new Date(`${dateOnly}T${normalizedTime}`);
  if (Number.isNaN(appointmentDateTime.getTime())) return false;

  return appointmentDateTime < new Date();
};

const isUpcomingStatus = (status: Appointment['status']): boolean =>
  status === AppointmentStatus.Upcoming ||
  String(status).toLowerCase() === 'upcoming' ||
  Number(status) === 0;

export const MainPage = () => {
  const user = useUserStore((state) => state.user);
  const hasRole = useUserStore((state) => state.hasRole);

  const appointments = useLoaderData() as Appointment[];
  const revalidator = useRevalidator();
  const navigation = useNavigation();

  const [isCreateOpen, setIsCreateOpen] = useState<boolean>(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const isRevalidating = revalidator.state === 'loading' || navigation.state === 'loading';

  const isDoctor = hasRole('Doctor');
  const isAdmin = hasRole('Admin');
  const canCreate = hasRole(['Patient', 'Admin']);

  const handleSaveAppointment = async (newAppointment: Omit<Appointment, 'id'>) => {
    setActionError(null);
    try {
      await appointmentApi.post('', newAppointment);
      toast.success('Appointment created successfully');
      revalidator.revalidate();
    } catch (error) {
      console.error('Failed to create appointment:', error);
      setActionError('Failed to create appointment.');
      toast.error('Failed to create appointment.');
      throw error;
    }
  };

  // Express past "Upcoming" appointments as "Cancelled"
  const normalizedAppointments: Appointment[] = appointments.map((app) =>
    isUpcomingStatus(app.status) && isPastAppointment(app)
      ? { ...app, status: AppointmentStatus.Cancelled }
      : app
  );

  const upcomingCount = normalizedAppointments.filter(
    (app) => app.status === AppointmentStatus.Upcoming
  ).length;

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

  const countLabel = isDoctor ? 'Upcoming Patients' : 'Upcoming Visits';

  return (
    <Layout user={user}>
      <div>
        <h1 className="text-2xl font-bold text-slate-900">{pageTitle}</h1>
      </div>

      <div className="mt-4.5 bg-white rounded-xl border border-slate-200 shadow-sm p-6">
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center pb-4 border-b border-slate-100 gap-4">
          <h2 className="text-lg font-bold text-slate-800">{sectionTitle}</h2>

          <div className="flex items-center gap-6">
            {canCreate && (
              <button
                type="button"
                onClick={() => setIsCreateOpen(true)}
                className="inline-flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold rounded-lg shadow-sm transition-colors cursor-pointer"
              >
                Create Appointment
              </button>
            )}

            <div className="text-right">
              <span className="text-xs font-semibold tracking-wider text-slate-400 uppercase block">
                {countLabel}
              </span>
              <p className="text-2xl font-extrabold text-slate-900 leading-tight">
                {upcomingCount}
              </p>
            </div>
          </div>
        </div>

        {actionError && (
          <div className="mt-4 py-3 px-4 text-center text-red-600 bg-red-50 rounded-lg text-sm border border-red-200">
            {actionError}
          </div>
        )}

        <div className="mt-6 space-y-4">
          {isRevalidating ? (
            <div className="py-12 text-center text-slate-400 font-medium animate-pulse">
              Refreshing appointments...
            </div>
          ) : normalizedAppointments.length > 0 ? (
            normalizedAppointments.map((appointment) => (
              <AppointmentCard key={appointment.id} appointment={appointment} />
            ))
          ) : (
            <div className="text-sm text-slate-500 py-12 text-center rounded-lg bg-slate-50 border border-dashed border-slate-200">
              {isDoctor
                ? 'No consultations scheduled for your patients.'
                : 'No appointments scheduled.'}
            </div>
          )}
        </div>
      </div>

      <CreateAppointmentTab
        isOpen={isCreateOpen}
        onClose={() => setIsCreateOpen(false)}
        onSave={handleSaveAppointment}
      />
    </Layout>
  );
};