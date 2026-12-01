interface AppointmentsHeaderProps {
  title: string;
  countLabel: string;
  upcomingCount: number;
  canCreate: boolean;
  onOpenCreate: () => void;
}

export const AppointmentsHeader = ({title, countLabel, upcomingCount, canCreate, onOpenCreate}: AppointmentsHeaderProps) => {
  return (
    <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center pb-4 border-b border-slate-100 gap-4">
      <h2 className="text-lg font-bold text-slate-800">{title}</h2>

      <div className="flex items-center gap-6">
        {canCreate && (
          <button
            type="button"
            onClick={onOpenCreate}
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
  );
};