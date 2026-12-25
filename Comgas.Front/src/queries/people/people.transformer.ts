import type { CustomerPage, Manager } from 'interfaces/people';
import type { Schemas } from 'libs/api/schemas';

export const toCustomerPage = (dto: Schemas['CustomerSummaryPageDto']): CustomerPage => ({
  totalCount: dto.totalCount,
  totalPages: dto.totalPages,
  items: dto.items.map((item) => ({
    customerId: item.customerId,
    hasAccount: item.hasAccount,
    isEmailConfirmed: item.isEmailConfirmed,
    fullName: item.fullName,
    email: item.email,
    phone: item.phone ?? null,
    contracts: item.contracts.map((contract) => ({
      contractNumber: contract.contractNumber,
      isActive: contract.status === 'Active',
      municipalityName: contract.municipalityName ?? null,
      orders: contract.ordersQuantity,
      openOrders: contract.openOrdersQuantity,
    })),
  })),
});

const statusOf = (dto: Schemas['StaffMemberDto']): Manager['status'] => {
  if (!dto.isActive) {
    return 'Inactive';
  }
  return dto.isInvitationPending ? 'Pending' : 'Active';
};

/** La API devuelve todo el equipo: aquí solo interesan los gestores. */
export const toManagers = (dtos: Schemas['StaffMemberDto'][]): Manager[] =>
  dtos
    .filter((dto) => dto.role === 'Manager')
    .map((dto) => ({
      userId: dto.userId,
      fullName: dto.fullName,
      email: dto.email,
      status: statusOf(dto),
      lastLoginAt: dto.lastLoginAt ?? null,
    }));
