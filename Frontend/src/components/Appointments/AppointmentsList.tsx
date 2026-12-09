import type { Appointment } from '../../types/appointment';
import { AppointmentCard } from './AppointmentCard';

interface AppointmentsListProps {
  appointments: Appointment[];
  isLoading: boolean;
  emptyMessage: string;
  onDeleteAppointment?: (appointmentId: string) => Promise<void>;
  onEditAppointment?: (appointment: Appointment) => void;
}

export const AppointmentsList = ({
  appointments,
  isLoading,
  emptyMessage,
  onDeleteAppointment,
  onEditAppointment,
}: AppointmentsListProps) => {
  if (isLoading) {
    return (
      <div className="py-12 text-center text-slate-400 font-medium animate-pulse">
        Refreshing appointments...
      </div>
    );
  }

  if (appointments.length === 0) {
    return (
      <div className="text-sm text-slate-500 py-12 text-center rounded-lg bg-slate-50 border border-dashed border-slate-200">
        {emptyMessage}
      </div>
    );
  }

  return (
    <div className="space-y-4">
      {appointments.map((appointment) => (
        <AppointmentCard
          key={appointment.id}
          appointment={appointment}
          onDelete={onDeleteAppointment}
          onEdit={onEditAppointment}
        />
      ))}
    </div>
  );
};