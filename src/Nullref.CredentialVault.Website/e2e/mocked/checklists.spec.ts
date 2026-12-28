import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('Checklists, attestations and signatures', () => {
  test('Dana completes and signs an ICU checklist, a credentialer reviews it and it goes on her file', async ({ browser }) => {
    // The credentialer sends the checklist.
    const staff = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana?tab=checklists')
    await expect(staff.page.getByRole('heading', { name: 'Skills checklists' })).toBeVisible()
    await staff.page.getByRole('button', { name: 'Send a checklist' }).click()
    await staff.page.getByLabel('Checklist', { exact: true }).selectOption({ label: 'ICU RN skills checklist' })
    await staff.page.getByRole('button', { name: 'Send', exact: true }).click()
    await expect(staff.page.getByRole('row', { name: /ICU RN skills checklist/ })).toContainText('Waiting for the clinician')

    // Dana fills it in, one section at a time, and signs.
    const dana = await openAs(browser, 'clinician', '/me', { world: staff.world, scenario: staff.scenario })
    await expect(dana.page.getByRole('heading', { name: 'Checklists and statements' })).toBeVisible()
    await dana.page.getByRole('link', { name: 'Start' }).click()
    await expect(dana.page.getByRole('heading', { name: /Lines and drips/ })).toBeVisible()
    await dana.page.getByRole('group', { name: 'Central line care' }).getByLabel(/4 · Proficient/).check()
    await dana.page.getByRole('group', { name: 'Vasoactive drips' }).getByLabel(/3 · Competent/).check()
    await dana.page.getByRole('button', { name: 'Next section' }).click()
    await expect(dana.page.getByRole('heading', { name: /Ventilation/ })).toBeVisible()
    await dana.page.getByRole('group', { name: 'Ventilator management' }).getByLabel(/3 · Competent/).check()
    await dana.page.getByRole('button', { name: 'Review' }).click()
    await expect(dana.page.getByRole('heading', { name: 'Review your answers' })).toBeVisible()
    await dana.page.getByRole('button', { name: 'Sign and submit' }).click()

    const dialog = dana.page.getByRole('dialog', { name: 'Sign your checklist' })
    await expect(dialog.getByRole('button', { name: 'Sign and submit' })).toBeDisabled()
    await dialog.getByLabel('Type your full name to sign').fill('Dana Reyes')
    await dialog.getByRole('checkbox').check()
    await dialog.getByRole('button', { name: 'Sign and submit' }).click()
    await expect(dana.page.getByText('You signed this checklist.')).toBeVisible()

    // The credentialer reviews and accepts it.
    await staff.page.reload()
    await staff.page.getByRole('row', { name: /ICU RN skills checklist/ }).getByRole('button', { name: 'Review' }).click()
    await expect(staff.page.getByRole('dialog').getByText('Central line care')).toBeVisible()
    await staff.page.getByRole('button', { name: 'Accept and put on file' }).click()
    await expect(staff.page.getByRole('row', { name: /ICU RN skills checklist/ })).toContainText('On file')

    await staff.page.goto('/staff/clinicians/c-dana?tab=credentials')
    await expect(staff.page.getByText('ICU RN skills checklist').first()).toBeVisible()
  })

  test('a credentialer can send a checklist back with a note, and Dana sees it', async ({ browser }) => {
    const staff = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana?tab=checklists')
    staff.scenario.checklists.push({
      checklistAssignmentId: 'cl-back', clinicianId: 'c-dana', templateName: 'ED RN skills checklist', templateVersion: 1, status: 'Submitted', itemCount: 1, answeredCount: 1,
      assignedTimestamp: '2026-10-20T09:00:00', submittedTimestamp: '2026-10-21T09:00:00', reviewedTimestamp: null, reviewNote: null, credentialId: null, signatureId: 's',
      sections: (staff.scenario.checklistTemplates[1] as { sections: unknown }).sections, answers: [{ itemKey: 's1i1', rating: 4, frequency: null }],
    })
    await staff.page.reload()
    await staff.page.getByRole('row', { name: /ED RN skills checklist/ }).getByRole('button', { name: 'Review' }).click()
    await expect(staff.page.getByRole('button', { name: 'Send back' })).toBeDisabled()
    await staff.page.getByLabel('Note to the clinician').fill('Please re-check triage.')
    await staff.page.getByRole('button', { name: 'Send back' }).click()
    await expect(staff.page.getByRole('row', { name: /ED RN skills checklist/ })).toContainText('In progress')

    const dana = await openAs(browser, 'clinician', '/me/checklists/cl-back', { world: staff.world, scenario: staff.scenario })
    await expect(dana.page.getByText('Please re-check triage.')).toBeVisible()
  })

  test('Dana signs the background check disclosure, and the order no longer asks for a paper copy', async ({ browser }) => {
    const dana = await openAs(browser, 'clinician', '/me')
    await dana.page.getByRole('button', { name: 'Read and sign' }).first().click()
    const dialog = dana.page.getByRole('dialog')
    await dialog.getByLabel('Type your full name to sign').fill('Dana Reyes')
    await dialog.getByRole('checkbox').check()
    await dialog.getByRole('button', { name: 'Sign', exact: true }).click()
    await expect(dana.page.getByText(/Signed on/)).toBeVisible()

    const staff = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana?tab=health', { world: dana.world, scenario: dana.scenario })
    await staff.page.getByRole('button', { name: 'Order background check' }).click()
    await expect(staff.page.getByText(/signed the background check disclosure/)).toBeVisible()
    await expect(staff.page.getByLabel(/signed disclosure and authorization/)).toHaveCount(0)
    await expect(staff.page.getByRole('button', { name: 'Place order' })).toBeEnabled()
  })

  test('Dana signs a statement; staff see it signed; new wording asks her to sign again', async ({ browser }) => {
    const dana = await openAs(browser, 'clinician', '/me')
    const row = dana.page.getByRole('row', { name: /HIPAA privacy and security/ })
    await expect(row).toContainText('Not signed')
    await row.getByRole('button', { name: 'Read and sign' }).click()
    const dialog = dana.page.getByRole('dialog', { name: 'HIPAA privacy and security' })
    await expect(dialog.getByText(/protect patient information/)).toBeVisible()
    await dialog.getByLabel('Type your full name to sign').fill('Dana Reyes')
    await dialog.getByRole('checkbox').check()
    await dialog.getByRole('button', { name: 'Sign', exact: true }).click()
    await expect(row).toContainText('Signed')

    const admin = await openAs(browser, 'admin', '/staff/settings/attestations', { world: dana.world, scenario: dana.scenario })
    await admin.page.getByRole('row', { name: /HIPAA privacy and security/ }).getByRole('button', { name: 'Edit' }).click()
    await admin.page.getByLabel('Statement').fill('I understand my duty to protect patient information, including on my own phone.')
    await admin.page.getByRole('button', { name: 'Save' }).click()
    await expect(admin.page.getByRole('row', { name: /HIPAA privacy and security/ })).toContainText('2')

    await dana.page.reload()
    await expect(dana.page.getByRole('row', { name: /HIPAA privacy and security/ })).toContainText('Not signed')
  })

  test('a Viewer sees checklists but cannot send one; a Recruiter cannot review', async ({ browser }) => {
    const viewer = await openAs(browser, 'viewer', '/staff/clinicians/c-dana?tab=checklists')
    await expect(viewer.page.getByRole('heading', { name: 'Skills checklists' })).toBeVisible()
    await expect(viewer.page.getByRole('button', { name: 'Send a checklist' })).toHaveCount(0)
    const recruiter = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana?tab=checklists')
    await expect(recruiter.page.getByRole('button', { name: 'Send a checklist' })).toBeVisible()
    recruiter.scenario.checklists.push({
      checklistAssignmentId: 'cl-x', clinicianId: 'c-dana', templateName: 'ED RN skills checklist', templateVersion: 1, status: 'Submitted', itemCount: 1, answeredCount: 1,
      assignedTimestamp: '2026-10-20T09:00:00', submittedTimestamp: '2026-10-21T09:00:00', reviewedTimestamp: null, reviewNote: null, credentialId: null, signatureId: 's', sections: null, answers: null,
    })
    await recruiter.page.reload()
    await expect(recruiter.page.getByRole('row', { name: /ED RN skills checklist/ }).getByRole('button', { name: 'Review' })).toHaveCount(0)
  })
})
